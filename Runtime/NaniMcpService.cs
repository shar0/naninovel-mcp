using System;
using System.Collections.Generic;
using System.Linq;
using games.nanana.nanimcp.tools;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace games.nanana.nanimcp
{
    /// <summary>
    /// Editor-based MCP service manager that runs independently of Play Mode
    /// </summary>
#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public static class NaniMcpManager
    {
        public static NaniMcpServer Server { get; private set; }
        public static McpRegistry Registry { get; private set; }
        public static bool IsRunning => Server?.IsRunning ?? false;

        private static int port = 6274;
        private static bool autoStart = true;
        private static bool debugLogging = false;

        // Log Capture
        private static readonly object logLock = new object();
        private static readonly List<LogData> logBuffer = new List<LogData>();
        private const int MaxLogCount = 100;

        static NaniMcpManager()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall += Initialize;
#endif
        }

        private static void Initialize()
        {
            // Subscribe to logs
            Application.logMessageReceivedThreaded -= HandleLog;
            Application.logMessageReceivedThreaded += HandleLog;

#if UNITY_EDITOR
            // Load settings
            port = EditorPrefs.GetInt("NaniMCP_Port", 6274);
            autoStart = EditorPrefs.GetBool("NaniMCP_AutoStart", true);
            debugLogging = EditorPrefs.GetBool("NaniMCP_DebugLogging", false);

            if (autoStart)
            {
                StartServer();
            }

            EditorApplication.quitting += () => StopServer();
#endif
        }

        private static void HandleLog(string logString, string stackTrace, LogType type)
        {
            lock (logLock)
            {
                var log = new LogData
                {
                    type = type.ToString(),
                    message = logString,
                    stackTrace = stackTrace, // Optional: duplicate limit this?
                    timestamp = DateTime.Now.ToString("HH:mm:ss")
                };

                logBuffer.Add(log);

                if (logBuffer.Count > MaxLogCount)
                {
                    logBuffer.RemoveAt(0);
                }
            }
        }

        public static List<LogData> GetLogs(int count = 50, string minLevel = null)
        {
            lock (logLock)
            {
                var query = logBuffer.AsEnumerable();

                if (!string.IsNullOrEmpty(minLevel))
                {
                    // Filter logic
                    // Levels: Info (Log), Warning, Error, Exception
                    // If minLevel is Warning, show Warning, Error, Exception, Assert. (Exclude Log)
                    
                    if (minLevel.Equals("Warning", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(l => l.type != "Log");
                    }
                    else if (minLevel.Equals("Error", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(l => l.type != "Log" && l.type != "Warning");
                    }
                    else if (minLevel.Equals("Exception", StringComparison.OrdinalIgnoreCase))
                    {
                        query = query.Where(l => l.type == "Exception");
                    }
                }

                // Get last N
                var list = query.ToList();
                int start = Math.Max(0, list.Count - count);
                return list.GetRange(start, list.Count - start);
            }
        }

        public static void ClearLogs()
        {
            lock(logLock)
            {
                logBuffer.Clear();
            }
        }

        public static void StartServer()
        {
            if (Server != null && Server.IsRunning)
            {
                Debug.LogWarning("[NaniMCP] Server is already running");
                return;
            }

            Registry = new McpRegistry();
            RegisterAllTools();

            Server = new NaniMcpServer(Registry, port, debugLogging);
            _ = Server.StartAsync();

            Debug.Log($"[NaniMCP] Server started on port {port}");
        }

        public static void StopServer()
        {
            Server?.Stop();
            Server?.Dispose();
            Server = null;
            Registry?.Clear();
            Registry = null;

            Debug.Log("[NaniMCP] Server stopped");
        }

        public static void SetPort(int newPort)
        {
            port = newPort;
#if UNITY_EDITOR
            EditorPrefs.SetInt("NaniMCP_Port", port);
#endif
        }

        public static void SetAutoStart(bool value)
        {
            autoStart = value;
#if UNITY_EDITOR
            EditorPrefs.SetBool("NaniMCP_AutoStart", value);
#endif
        }

        public static void SetDebugLogging(bool value)
        {
            debugLogging = value;
            if (Server != null) Server.DebugLogging = value;
#if UNITY_EDITOR
            EditorPrefs.SetBool("NaniMCP_DebugLogging", value);
#endif
        }

        public static int GetPort() => port;
        public static bool GetAutoStart() => autoStart;
        public static bool GetDebugLogging() => debugLogging;

        private static void RegisterAllTools()
        {
            // Logging
            Registry.RegisterTool(new GetConsoleLogsTool());

            // Screenshot (visual verification)
            Registry.RegisterTool(new ScreenshotTool());

            // NaniScript file operations (CRUD)
            Registry.RegisterTool(new ListScriptsTool());
            Registry.RegisterTool(new ReadScriptTool());
            Registry.RegisterTool(new WriteScriptTool());
            Registry.RegisterTool(new EditScriptTool());
            Registry.RegisterTool(new DeleteScriptTool());

            // Unity Editor controls
            Registry.RegisterTool(new ListScenesTool());
            Registry.RegisterTool(new EnterPlayModeTool());
            Registry.RegisterTool(new ExitPlayModeTool());
            Registry.RegisterTool(new GetUnityStatusTool());

            // Playback controls (require Play Mode)
            Registry.RegisterTool(new ExecuteCommandTool());
            Registry.RegisterTool(new PlayScriptTool());
            Registry.RegisterTool(new StopPlayerTool());
            Registry.RegisterTool(new QuickPlayTool());
            Registry.RegisterTool(new GotoLabelTool());
            Registry.RegisterTool(new GetPlaybackStatusTool());

            // Scene state (require Play Mode)
            Registry.RegisterTool(new SceneStateTool());

            // Variables (require Play Mode)
            Registry.RegisterTool(new GetVariablesTool());
            Registry.RegisterTool(new SetVariableTool());

            // Input simulation (require Play Mode)
            Registry.RegisterTool(new SimulateKeyTool());
            Registry.RegisterTool(new SimulateClickTool());
            Registry.RegisterTool(new ContinueDialogueTool());
        }
    }

    [Serializable]
    public class LogData
    {
        public string type;
        public string message;
        public string stackTrace;
        public string timestamp;
    }

    /// <summary>
    /// Naninovel engine service for Play Mode integration (optional)
    /// </summary>
#if NANINOVEL_AVAILABLE
    [Naninovel.InitializeAtRuntime]
    public class NaniMcpService : Naninovel.IEngineService
    {
        private NaniMcpConfiguration config;

        public NaniMcpService(NaniMcpConfiguration config)
        {
            this.config = config;
        }

        public Naninovel.UniTask InitializeService()
        {
            // Server is now managed by NaniMcpManager
            Debug.Log("[NaniMCP] Naninovel engine service initialized");
            return Naninovel.UniTask.CompletedTask;
        }

        public void ResetService() { }
        public void DestroyService() { }
    }
#endif

    /// <summary>
    /// Configuration for NaniMCP
    /// </summary>
#if NANINOVEL_AVAILABLE
    public class NaniMcpConfiguration : Naninovel.Configuration
    {
        [Tooltip("Port for the WebSocket server")]
        public int Port = 6274;

        [Tooltip("Automatically start the MCP server when Unity Editor opens")]
        public bool AutoStartServer = true;

        [Tooltip("Enable debug logging")]
        public bool DebugLogging = true;
    }
#endif
}
