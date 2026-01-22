using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Naninovel;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Plays a script directly, bypassing title screen
    /// </summary>
    [McpTool("quick_play", "Plays a script directly, bypassing the title screen")]
    public class QuickPlayTool : IMcpTool
    {
        public string Name => "quick_play";
        public string Description => "Starts playing a NaniScript immediately, skipping the title screen. Useful for testing specific scenes.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["script"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Script path to play (e.g., 'events/event_day0' or just 'Main')"
                    },
                    ["label"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Optional label to start from within the script"
                    },
                    ["resetState"] = new McpPropertySchema
                    {
                        type = "boolean",
                        description = "Reset game state before playing (default: true)"
                    }
                },
                required = new List<string> { "script" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("script", out var scriptObj) || string.IsNullOrEmpty(scriptObj?.ToString()))
                return ErrorResult("Missing required 'script' argument");

            if (!Application.isPlaying)
                return ErrorResult("Unity must be in Play Mode. Use Editor > Play or press Ctrl+P first.");

            try
            {
                if (!Engine.Initialized)
                {
                    // Wait for engine initialization
                    await UniTask.WaitUntil(() => Engine.Initialized);
                }

                var scriptName = scriptObj.ToString();
                string label = null;
                bool resetState = true;

                if (arguments.TryGetValue("label", out var labelObj))
                    label = labelObj?.ToString();
                if (arguments.TryGetValue("resetState", out var resetObj))
                    resetState = Convert.ToBoolean(resetObj);

                var scriptPlayer = Engine.GetService<IScriptPlayer>();
                var stateManager = Engine.GetService<IStateManager>();
                var uiManager = Engine.GetService<IUIManager>();

                // Hide title UI if visible
                var titleUI = uiManager?.GetUI<Naninovel.UI.ITitleUI>();
                if (titleUI != null && titleUI.Visible)
                {
                    titleUI.Hide();
                }

                // Reset state if requested
                if (resetState)
                {
                    await stateManager.ResetState();
                }

                // Stop current playback
                if (scriptPlayer.Playing)
                {
                    scriptPlayer.Stop();
                }

                // Get start line from label
                int startLine = 0;
                if (!string.IsNullOrEmpty(label))
                {
                    var scriptManager = Engine.GetService<IScriptManager>();
                    var scriptResource = await scriptManager.ScriptLoader.Load(scriptName);
                    if (scriptResource?.Object != null)
                    {
                        startLine = scriptResource.Object.GetLineIndexForLabel(label);
                        if (startLine == -1)
                        {
                            startLine = 0;
                            Debug.LogWarning($"[NaniMCP] Label '{label}' not found, starting from beginning.");
                        }
                    }
                }

                // Start playing
                await scriptPlayer.LoadAndPlay(scriptName, startLine);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Now playing: {scriptName}" + (!string.IsNullOrEmpty(label) ? $" from label '{label}'" : "")
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to play script: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Gets the current playback status, including any recent errors
    /// </summary>
    [McpTool("get_playback_status", "Gets the current script playback status and recent error info")]
    public class GetPlaybackStatusTool : IMcpTool
    {
        public string Name => "get_playback_status";
        public string Description => "Returns detailed information about the current script playback state.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema { type = "object" };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!Application.isPlaying || !Engine.Initialized)
            {
                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = "{ \"status\": \"not_playing\", \"message\": \"Game is not running\" }"
                        }
                    }
                };
            }

            try
            {
                var scriptPlayer = Engine.GetService<IScriptPlayer>();
                var status = new PlaybackStatus
                {
                    isPlaying = scriptPlayer.Playing,
                    isPaused = !scriptPlayer.Playing && scriptPlayer.PlayedScript != null,
                    waitingForInput = scriptPlayer.WaitingForInput,
                    currentScript = scriptPlayer.PlayedScript?.Path,
                    currentLine = scriptPlayer.PlayedIndex,
                    currentLabel = GetCurrentLabel(scriptPlayer)
                };

                // Add error info
                var errors = NaniMcpManager.GetLogs(100, "Error");
                status.errorCount = errors.Count;
                if (errors.Count > 0)
                {
                    status.lastErrorMessage = errors[errors.Count - 1].message;
                }

                var json = JsonUtility.ToJson(status, true);
                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = json }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to get status: {ex.Message}");
            }
        }

        private string GetCurrentLabel(IScriptPlayer player)
        {
            if (player.PlayedScript == null) return null;
            return player.PlayedScript.GetLabelForLine(player.PlayedIndex);
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    [Serializable]
    public class PlaybackStatus
    {
        public bool isPlaying;
        public bool isPaused;
        public bool waitingForInput;
        public string currentScript;
        public int currentLine;
        public string currentLabel;
        public int errorCount;
        public string lastErrorMessage;
    }

    /// <summary>
    /// Skips to a specific label in the current script
    /// </summary>
    [McpTool("goto_label", "Jumps to a specific label in the current or specified script")]
    public class GotoLabelTool : IMcpTool
    {
        public string Name => "goto_label";
        public string Description => "Jumps playback to the specified label. Can optionally specify a different script.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["label"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Label to jump to (e.g., 'MyLabel')"
                    },
                    ["script"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Optional script to switch to (if different from current)"
                    }
                },
                required = new List<string> { "label" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("label", out var labelObj) || string.IsNullOrEmpty(labelObj?.ToString()))
                return ErrorResult("Missing required 'label' argument");

            if (!Application.isPlaying || !Engine.Initialized)
                return ErrorResult("Game must be running");

            try
            {
                var label = labelObj.ToString();
                string scriptName = null;
                
                if (arguments.TryGetValue("script", out var scriptObj))
                    scriptName = scriptObj?.ToString();

                var scriptPlayer = Engine.GetService<IScriptPlayer>();

                if (string.IsNullOrEmpty(scriptName) && scriptPlayer.PlayedScript != null)
                {
                    // Jump within current script
                    var lineIndex = scriptPlayer.PlayedScript.GetLineIndexForLabel(label);
                    if (lineIndex == -1)
                        return ErrorResult($"Label '{label}' not found in current script");

                    scriptPlayer.ResumeAtLabel(label);
                }
                else
                {
                    // Load new script and jump to label
                    if (string.IsNullOrEmpty(scriptName))
                        return ErrorResult("No script specified and no script currently playing");

                    var scriptManager = Engine.GetService<IScriptManager>();
                    var scriptResource = await scriptManager.ScriptLoader.Load(scriptName);
                    if (scriptResource?.Object == null)
                        return ErrorResult($"Script not found: {scriptName}");

                    var lineIndex = scriptResource.Object.GetLineIndexForLabel(label);
                    if (lineIndex == -1)
                        return ErrorResult($"Label '{label}' not found in script '{scriptName}'");

                    await scriptPlayer.LoadAndPlay(scriptName, lineIndex);
                }

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Jumped to label: {label}" + (!string.IsNullOrEmpty(scriptName) ? $" in {scriptName}" : "")
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to goto label: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }
}
