using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;

namespace games.nanana.nanimcp.editor
{
    /// <summary>
    /// UIToolkit-based Editor window for Nani MCP Server management
    /// </summary>
    public class NaniMcpEditorWindow : EditorWindow
    {
        private VisualElement statusIndicator;
        private Label statusText;
        private Label endpointText;
        private Label clientsText;
        private Label toolsText;
        private Button startBtn;
        private Button stopBtn;
        private Button copyEndpointBtn;
        private Button clearLogBtn;
        private Toggle autoScrollToggle;
        private Toggle autoStartToggle;
        private IntegerField portField;
        private ScrollView logScroll;
        private VisualElement logContainer;

        private List<string> logMessages = new List<string>();
        private const int MaxLogMessages = 200;
        private bool autoScroll = true;

        [MenuItem("Window/Nani MCP/Server Status")]
        public static void ShowWindow()
        {
            var window = GetWindow<NaniMcpEditorWindow>();
            window.titleContent = new GUIContent("Nani MCP");
            window.minSize = new Vector2(380, 500);
        }

        public void CreateGUI()
        {
            BuildUI();

            // Bind events
            startBtn?.RegisterCallback<ClickEvent>(evt => StartServer());
            stopBtn?.RegisterCallback<ClickEvent>(evt => StopServer());
            copyEndpointBtn?.RegisterCallback<ClickEvent>(evt => CopyEndpoint());
            clearLogBtn?.RegisterCallback<ClickEvent>(evt => ClearLog());
            autoScrollToggle?.RegisterValueChangedCallback(evt => autoScroll = evt.newValue);
            autoStartToggle?.RegisterValueChangedCallback(evt => NaniMcpManager.SetAutoStart(evt.newValue));
            portField?.RegisterValueChangedCallback(evt => NaniMcpManager.SetPort(evt.newValue));

            // Initial state
            UpdateUI();
            SubscribeToServerEvents();
            
            // Schedule periodic updates
            rootVisualElement.schedule.Execute(UpdateUI).Every(500);
        }

        private void BuildUI()
        {
            var root = rootVisualElement;
            root.style.backgroundColor = new Color(0.17f, 0.17f, 0.17f);
            root.style.paddingTop = 8;
            root.style.paddingBottom = 8;
            root.style.paddingLeft = 8;
            root.style.paddingRight = 8;

            // Header
            var header = CreateHeader();
            root.Add(header);

            // Status Panel
            var statusPanel = CreatePanel("Server Status");
            statusPanel.Add(CreateStatusRow());
            statusPanel.Add(CreateEndpointRow());
            statusPanel.Add(CreateClientsRow());
            statusPanel.Add(CreateToolsRow());
            root.Add(statusPanel);

            // Controls
            var controls = CreateControls();
            root.Add(controls);

            // Settings Panel
            var settingsPanel = CreateSettingsPanel();
            root.Add(settingsPanel);

            // Log Panel
            var logPanel = CreateLogPanel();
            root.Add(logPanel);

            // Footer
            var footer = CreateFooter();
            root.Add(footer);
        }

        private VisualElement CreateHeader()
        {
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            header.style.paddingTop = 8;
            header.style.paddingBottom = 8;
            header.style.paddingLeft = 12;
            header.style.paddingRight = 12;
            header.style.marginBottom = 8;
            header.style.backgroundColor = new Color(0.22f, 0.22f, 0.22f);
            header.style.flexShrink = 0;
            SetBorderRadius(header, 4);

            var title = new Label("Nani MCP Server");
            title.style.fontSize = 16;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = new Color(0.38f, 0.85f, 0.98f);
            header.Add(title);

            var version = new Label("v0.1.0");
            version.style.fontSize = 11;
            version.style.color = new Color(0.53f, 0.53f, 0.53f);
            header.Add(version);

            return header;
        }

        private VisualElement CreateStatusRow()
        {
            var row = CreateRow();
            row.Add(CreateLabel("Status:", 70));
            
            statusIndicator = new VisualElement();
            statusIndicator.style.width = 10;
            statusIndicator.style.height = 10;
            SetBorderRadius(statusIndicator, 5);
            statusIndicator.style.marginRight = 6;
            statusIndicator.style.backgroundColor = new Color(0.4f, 0.4f, 0.4f);
            row.Add(statusIndicator);
            
            statusText = new Label("Not Running");
            statusText.style.color = new Color(0.93f, 0.93f, 0.93f);
            statusText.style.fontSize = 11;
            row.Add(statusText);
            
            return row;
        }

        private VisualElement CreateEndpointRow()
        {
            var row = CreateRow();
            row.Add(CreateLabel("Endpoint:", 70));
            
            endpointText = new Label("http://localhost:6274");
            endpointText.style.color = new Color(0.38f, 0.85f, 0.98f);
            endpointText.style.fontSize = 11;
            endpointText.style.unityFontStyleAndWeight = FontStyle.Italic;
            endpointText.style.flexGrow = 1;
            row.Add(endpointText);
            
            copyEndpointBtn = new Button(() => CopyEndpoint()) { text = "Copy" };
            copyEndpointBtn.style.height = 20;
            copyEndpointBtn.style.fontSize = 10;
            copyEndpointBtn.style.marginLeft = 8;
            row.Add(copyEndpointBtn);
            
            return row;
        }

        private VisualElement CreateClientsRow()
        {
            var row = CreateRow();
            row.Add(CreateLabel("Clients:", 70));
            
            clientsText = new Label("0");
            clientsText.style.color = new Color(0.93f, 0.93f, 0.93f);
            clientsText.style.fontSize = 11;
            row.Add(clientsText);
            
            return row;
        }

        private VisualElement CreateToolsRow()
        {
            var row = CreateRow();
            row.Add(CreateLabel("Tools:", 70));
            
            toolsText = new Label("0 registered");
            toolsText.style.color = new Color(0.93f, 0.93f, 0.93f);
            toolsText.style.fontSize = 11;
            row.Add(toolsText);
            
            return row;
        }

        private VisualElement CreateControls()
        {
            var container = new VisualElement();
            container.style.marginBottom = 8;
            container.style.flexShrink = 0;

            // Server controls row
            var serverRow = new VisualElement();
            serverRow.style.flexDirection = FlexDirection.Row;
            serverRow.style.justifyContent = Justify.Center;
            serverRow.style.marginBottom = 8;

            startBtn = new Button(() => StartServer()) { text = "▶ Start Server" };
            startBtn.style.height = 32;
            startBtn.style.minWidth = 140;
            startBtn.style.marginRight = 4;
            SetBorderRadius(startBtn, 4);
            startBtn.style.fontSize = 12;
            startBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            startBtn.style.backgroundColor = new Color(0.18f, 0.35f, 0.18f);
            serverRow.Add(startBtn);

            stopBtn = new Button(() => StopServer()) { text = "■ Stop Server" };
            stopBtn.style.height = 32;
            stopBtn.style.minWidth = 140;
            stopBtn.style.marginLeft = 4;
            SetBorderRadius(stopBtn, 4);
            stopBtn.style.fontSize = 12;
            stopBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            stopBtn.style.backgroundColor = new Color(0.35f, 0.18f, 0.18f);
            serverRow.Add(stopBtn);

            container.Add(serverRow);

            // Game controls row
            var gameRow = new VisualElement();
            gameRow.style.flexDirection = FlexDirection.Row;
            gameRow.style.justifyContent = Justify.Center;

            var playGameBtn = new Button(() => TogglePlayMode()) { text = "🎮 Play Game" };
            playGameBtn.style.height = 28;
            playGameBtn.style.minWidth = 290;
            SetBorderRadius(playGameBtn, 4);
            playGameBtn.style.fontSize = 11;
            playGameBtn.style.backgroundColor = new Color(0.2f, 0.3f, 0.5f);
            
            // Update button text based on play mode
            rootVisualElement.schedule.Execute(() =>
            {
                if (Application.isPlaying)
                {
                    playGameBtn.text = "⏹ Stop Game";
                    playGameBtn.style.backgroundColor = new Color(0.5f, 0.2f, 0.2f);
                }
                else
                {
                    playGameBtn.text = "🎮 Play Game";
                    playGameBtn.style.backgroundColor = new Color(0.2f, 0.3f, 0.5f);
                }
            }).Every(500);
            
            gameRow.Add(playGameBtn);
            container.Add(gameRow);

            return container;
        }

        private void TogglePlayMode()
        {
            EditorApplication.isPlaying = !EditorApplication.isPlaying;
        }

        private VisualElement CreateSettingsPanel()
        {
            var panel = CreatePanel("Settings");

            var portRow = CreateRow();
            portRow.Add(CreateLabel("Port:", 70));
            portField = new IntegerField();
            portField.value = NaniMcpManager.GetPort();
            portField.style.width = 80;
            portRow.Add(portField);
            
            var restartNote = new Label("(restart server to apply)");
            restartNote.style.fontSize = 9;
            restartNote.style.color = new Color(0.5f, 0.5f, 0.5f);
            restartNote.style.marginLeft = 8;
            portRow.Add(restartNote);
            panel.Add(portRow);

            var autoStartRow = CreateRow();
            autoStartToggle = new Toggle("Auto-start on Editor launch");
            autoStartToggle.value = NaniMcpManager.GetAutoStart();
            autoStartRow.Add(autoStartToggle);
            panel.Add(autoStartRow);

            var debugLogRow = CreateRow();
            var debugLogToggle = new Toggle("Enable Debug Logging");
            debugLogToggle.value = NaniMcpManager.GetDebugLogging();
            debugLogToggle.RegisterValueChangedCallback(evt => NaniMcpManager.SetDebugLogging(evt.newValue));
            debugLogRow.Add(debugLogToggle);
            panel.Add(debugLogRow);

            return panel;
        }

        private VisualElement CreateLogPanel()
        {
            var panel = CreatePanel("Server Log");
            // Use flexGrow 1 to take remaining space, but set minHeight to avoid collapse
            panel.style.flexGrow = 1; 
            panel.style.minHeight = 100;
            // Ensure verify overflow hidden to contain scrollview
            panel.style.overflow = Overflow.Hidden; 

            var logHeader = new VisualElement();
            logHeader.style.flexDirection = FlexDirection.Row;
            logHeader.style.alignItems = Align.Center;
            logHeader.style.marginBottom = 8;
            // Prevent header from shrinking
            logHeader.style.flexShrink = 0;

            autoScrollToggle = new Toggle("Auto-scroll");
            autoScrollToggle.value = true;
            autoScrollToggle.style.marginRight = 8;
            logHeader.Add(autoScrollToggle);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            logHeader.Add(spacer);

            clearLogBtn = new Button(() => ClearLog()) { text = "Clear" };
            clearLogBtn.style.height = 20;
            clearLogBtn.style.fontSize = 10;
            logHeader.Add(clearLogBtn);

            panel.Add(logHeader);

            logScroll = new ScrollView();
            logScroll.style.flexGrow = 1;
            logScroll.style.backgroundColor = new Color(0.12f, 0.12f, 0.12f);
            SetBorderRadius(logScroll, 3);

            logContainer = new VisualElement();
            logScroll.Add(logContainer);
            panel.Add(logScroll);

            return panel;
        }

        private VisualElement CreateFooter()
        {
            var footer = new VisualElement();
            footer.style.paddingTop = 8;
            footer.style.alignItems = Align.Center;
            footer.style.flexShrink = 0;

            var text = new Label("Nani MCP - AI-Powered Visual Novel Script Authoring");
            text.style.fontSize = 10;
            text.style.color = new Color(0.33f, 0.33f, 0.33f);
            text.style.unityFontStyleAndWeight = FontStyle.Italic;
            footer.Add(text);

            return footer;
        }

        private VisualElement CreatePanel(string title)
        {
            var panel = new VisualElement();
            panel.style.backgroundColor = new Color(0.22f, 0.22f, 0.22f);
            SetBorderRadius(panel, 4);
            panel.style.paddingTop = 12;
            panel.style.paddingBottom = 12;
            panel.style.paddingLeft = 12;
            panel.style.paddingRight = 12;
            panel.style.marginBottom = 8;
            panel.style.flexShrink = 0;

            var titleLabel = new Label(title);
            titleLabel.style.fontSize = 12;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.color = new Color(0.8f, 0.8f, 0.8f);
            titleLabel.style.marginBottom = 8;
            panel.Add(titleLabel);

            return panel;
        }

        private VisualElement CreateRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 6;
            return row;
        }

        private Label CreateLabel(string text, int width)
        {
            var label = new Label(text);
            label.style.width = width;
            label.style.color = new Color(0.6f, 0.6f, 0.6f);
            label.style.fontSize = 11;
            return label;
        }

        private void SetBorderRadius(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = radius;
            element.style.borderTopRightRadius = radius;
            element.style.borderBottomLeftRadius = radius;
            element.style.borderBottomRightRadius = radius;
        }

        private void OnEnable()
        {
            SubscribeToServerEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromServerEvents();
        }

        private void SubscribeToServerEvents()
        {
            if (NaniMcpManager.Server != null)
            {
                NaniMcpManager.Server.OnLog -= AddLogMessage;
                NaniMcpManager.Server.OnLog += AddLogMessage;
                NaniMcpManager.Server.OnClientConnected -= OnClientConnected;
                NaniMcpManager.Server.OnClientConnected += OnClientConnected;
                NaniMcpManager.Server.OnClientDisconnected -= OnClientDisconnected;
                NaniMcpManager.Server.OnClientDisconnected += OnClientDisconnected;
            }
        }

        private void UnsubscribeFromServerEvents()
        {
            if (NaniMcpManager.Server != null)
            {
                NaniMcpManager.Server.OnLog -= AddLogMessage;
                NaniMcpManager.Server.OnClientConnected -= OnClientConnected;
                NaniMcpManager.Server.OnClientDisconnected -= OnClientDisconnected;
            }
        }

        private void OnClientConnected(string id, string addr)
        {
            AddLogMessage($"[DEBUG] Client connected: {id} from {addr}");
        }

        private void OnClientDisconnected(string id)
        {
            AddLogMessage($"[DEBUG] Client disconnected: {id}");
        }

        private void AddLogMessage(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            logMessages.Add($"[{timestamp}] {message}");
            
            if (logMessages.Count > MaxLogMessages)
                logMessages.RemoveAt(0);

            EditorApplication.delayCall += RefreshLogUI;
        }

        private void RefreshLogUI()
        {
            if (logContainer == null) return;

            logContainer.Clear();
            
            foreach (var msg in logMessages)
            {
                var label = new Label(msg);
                label.style.fontSize = 10;
                label.style.paddingTop = 2;
                label.style.paddingBottom = 2;
                label.style.paddingLeft = 4;
                label.style.paddingRight = 4;
                label.style.whiteSpace = WhiteSpace.Normal;
                
                if (msg.Contains("[ERROR]"))
                    label.style.color = new Color(0.96f, 0.26f, 0.21f);
                else if (msg.Contains("[WARN]"))
                    label.style.color = new Color(1f, 0.6f, 0f);
                else if (msg.Contains("[DEBUG]"))
                    label.style.color = new Color(0.38f, 0.85f, 0.98f);
                else
                    label.style.color = new Color(0.8f, 0.8f, 0.8f);
                
                logContainer.Add(label);
            }

            if (autoScroll && logScroll != null)
                logScroll.scrollOffset = new Vector2(0, float.MaxValue);
        }

        private void UpdateUI()
        {
            if (statusIndicator == null) return;

            bool isRunning = NaniMcpManager.IsRunning;
            int port = NaniMcpManager.GetPort();
            int clients = NaniMcpManager.Server?.ConnectedClients ?? 0;
            int toolCount = NaniMcpManager.Registry?.Tools.Count ?? 0;

            // Status indicator
            if (isRunning)
            {
                statusIndicator.style.backgroundColor = new Color(0.3f, 0.69f, 0.31f);
                statusText.text = "Running";
            }
            else
            {
                statusIndicator.style.backgroundColor = new Color(0.96f, 0.26f, 0.21f);
                statusText.text = "Stopped";
            }

            // Update labels
            endpointText.text = $"http://localhost:{port}";
            clientsText.text = clients.ToString();
            toolsText.text = $"{toolCount} registered";

            // Button states
            startBtn.SetEnabled(!isRunning);
            stopBtn.SetEnabled(isRunning);

            // Resubscribe to events if server restarted
            SubscribeToServerEvents();
        }

        private void StartServer()
        {
            NaniMcpManager.StartServer();
            SubscribeToServerEvents();
            AddLogMessage("[DEBUG] Server started");
        }

        private void StopServer()
        {
            NaniMcpManager.StopServer();
            AddLogMessage("[DEBUG] Server stopped");
        }

        private void CopyEndpoint()
        {
            int port = NaniMcpManager.GetPort();
            GUIUtility.systemCopyBuffer = $"http://localhost:{port}";
            AddLogMessage("[DEBUG] Endpoint copied to clipboard");
        }

        private void ClearLog()
        {
            logMessages.Clear();
            logContainer?.Clear();
        }
    }
}
