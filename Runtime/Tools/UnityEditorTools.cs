using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Lists Unity scenes in the project
    /// </summary>
    [McpTool("list_scenes", "Lists Unity scenes in the Build Settings")]
    public class ListScenesTool : IMcpTool
    {
        public string Name => "list_scenes";
        public string Description => "Lists all Unity scenes configured in Build Settings.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema { type = "object" };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
#if UNITY_EDITOR
                var scenes = new List<SceneInfoData>();
                foreach (var scene in EditorBuildSettings.scenes)
                {
                    scenes.Add(new SceneInfoData
                    {
                        path = scene.path,
                        name = System.IO.Path.GetFileNameWithoutExtension(scene.path),
                        enabled = scene.enabled
                    });
                }
                
                var result = new { scenes };
                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = Newtonsoft.Json.JsonConvert.SerializeObject(result) }
                    }
                };
#else
                return ErrorResult("This tool is only available in Unity Editor");
#endif
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to list scenes: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    [Serializable]
    public class SceneInfoData
    {
        public string path;
        public string name;
        public bool enabled;
    }

    /// <summary>
    /// Enters Play Mode in Unity Editor
    /// </summary>
    [McpTool("enter_play_mode", "Enters Play Mode in Unity Editor")]
    public class EnterPlayModeTool : IMcpTool
    {
        public string Name => "enter_play_mode";
        public string Description => "Starts Unity Play Mode. The game will begin from the first scene in Build Settings (usually the title screen).";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["scene"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Optional scene path or name to load before entering Play Mode"
                    }
                }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                {
                    return new McpToolResult
                    {
                        content = new List<McpContent>
                        {
                            new McpContent { type = "text", text = "Already in Play Mode" }
                        }
                    };
                }

                // Optionally load a specific scene first
                if (arguments.TryGetValue("scene", out var sceneObj) && !string.IsNullOrEmpty(sceneObj?.ToString()))
                {
                    var scenePath = sceneObj.ToString();
                    // Find scene in build settings
                    foreach (var scene in EditorBuildSettings.scenes)
                    {
                        if (scene.path.Contains(scenePath) || 
                            System.IO.Path.GetFileNameWithoutExtension(scene.path) == scenePath)
                        {
                            EditorSceneManager.OpenScene(scene.path);
                            break;
                        }
                    }
                }

                // Enter Play Mode
                EditorApplication.isPlaying = true;

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = "Entering Play Mode..." }
                    }
                };
#else
                return ErrorResult("This tool is only available in Unity Editor");
#endif
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to enter Play Mode: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Exits Play Mode in Unity Editor
    /// </summary>
    [McpTool("exit_play_mode", "Exits Play Mode in Unity Editor")]
    public class ExitPlayModeTool : IMcpTool
    {
        public string Name => "exit_play_mode";
        public string Description => "Stops Unity Play Mode and returns to Edit Mode.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema { type = "object" };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    return new McpToolResult
                    {
                        content = new List<McpContent>
                        {
                            new McpContent { type = "text", text = "Not in Play Mode" }
                        }
                    };
                }

                EditorApplication.isPlaying = false;

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = "Exiting Play Mode..." }
                    }
                };
#else
                return ErrorResult("This tool is only available in Unity Editor");
#endif
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to exit Play Mode: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Gets current Unity Editor and Play Mode status
    /// </summary>
    [McpTool("get_unity_status", "Gets Unity Editor and Play Mode status")]
    public class GetUnityStatusTool : IMcpTool
    {
        public string Name => "get_unity_status";
        public string Description => "Returns the current Unity Editor status including Play Mode state, current scene, and project info.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema { type = "object" };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
                var status = new
                {
                    isPlaying = Application.isPlaying,
                    isPaused = Application.isPlaying && 
#if UNITY_EDITOR
                               EditorApplication.isPaused,
                    currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                    projectName = Application.productName,
                    unityVersion = Application.unityVersion,
                    platform = Application.platform.ToString(),
                    isEditor = Application.isEditor
#else
                               false,
                    currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                    projectName = Application.productName,
                    unityVersion = Application.unityVersion,
                    platform = Application.platform.ToString(),
                    isEditor = Application.isEditor
#endif
                };

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = Newtonsoft.Json.JsonConvert.SerializeObject(status) }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to get status: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }
}
