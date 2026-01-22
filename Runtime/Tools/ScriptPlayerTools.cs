using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Naninovel;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Executes Naninovel script commands directly
    /// </summary>
    [McpTool("execute_command", "Executes a single Naninovel script command")]
    public class ExecuteCommandTool : IMcpTool
    {
        public string Name => "execute_command";
        public string Description => "Executes a single Naninovel script command (e.g., '@char Yisha visible:true'). Use this to test scene staging and character positioning.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["command"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "The Naninovel command to execute (e.g., '@char Yisha visible:true pos:50,0')"
                    }
                },
                required = new List<string> { "command" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("command", out var cmdObj) || string.IsNullOrEmpty(cmdObj?.ToString()))
            {
                return ErrorResult("Missing required 'command' argument");
            }

            var commandText = cmdObj.ToString().Trim();
            
            // Ensure command starts with @
            if (!commandText.StartsWith("@") && !commandText.StartsWith("["))
            {
                commandText = "@" + commandText;
            }

            try
            {
                if (!Engine.Initialized)
                {
                    return ErrorResult("Naninovel engine is not initialized. Enter Play Mode first.");
                }

                var scriptPlayer = Engine.GetService<IScriptPlayer>();
                if (scriptPlayer == null)
                {
                    return ErrorResult("Script player service not available");
                }

                // Create a transient script from the single command and execute it
                var script = Script.FromTransient("mcp_command", commandText);
                if (script == null || script.Playlist == null || script.Playlist.Count == 0)
                {
                    return ErrorResult($"Failed to parse command: {commandText}");
                }

                // Get the first command from the playlist and execute it
                var command = script.Playlist[0];
                if (command == null)
                {
                    return ErrorResult($"Failed to parse command: {commandText}");
                }

                await command.Execute();

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Command executed successfully: {commandText}"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Command execution failed: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message)
        {
            return new McpToolResult
            {
                isError = true,
                content = new List<McpContent>
                {
                    new McpContent { type = "text", text = message }
                }
            };
        }
    }

    /// <summary>
    /// Controls script playback
    /// </summary>
    [McpTool("play_script", "Loads and plays a Naninovel script")]
    public class PlayScriptTool : IMcpTool
    {
        public string Name => "play_script";
        public string Description => "Loads and plays a Naninovel script by name. The script will start from the beginning.";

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
                        description = "The script name/path to play (e.g., 'events/event_day0')"
                    },
                    ["label"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Optional label to start from"
                    }
                },
                required = new List<string> { "script" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("script", out var scriptObj) || string.IsNullOrEmpty(scriptObj?.ToString()))
            {
                return ErrorResult("Missing required 'script' argument");
            }

            var scriptName = scriptObj.ToString();
            string label = null;
            if (arguments.TryGetValue("label", out var labelObj))
            {
                label = labelObj?.ToString();
            }

            try
            {
                if (!Engine.Initialized)
                {
                    return ErrorResult("Naninovel engine is not initialized. Enter Play Mode first.");
                }

                var scriptPlayer = Engine.GetService<IScriptPlayer>();
                var scriptManager = Engine.GetService<IScriptManager>();

                // Load script using the ScriptLoader
                var scriptResource = await scriptManager.ScriptLoader.Load(scriptName);
                if (scriptResource == null || scriptResource.Object == null)
                {
                    return ErrorResult($"Script not found: {scriptName}");
                }

                var script = scriptResource.Object;
                int startLine = 0;
                if (!string.IsNullOrEmpty(label))
                {
                    startLine = script.GetLineIndexForLabel(label);
                    if (startLine == -1)
                    {
                        startLine = 0;
                        Debug.LogWarning($"[NaniMCP] Label '{label}' not found in script '{scriptName}', starting from beginning.");
                    }
                }

                // Automatically hide TitleUI if it's visible, as this is a common issue when jumping to scripts directly
                var uiManager = Engine.GetService<IUIManager>();
                var titleUI = uiManager?.GetUI("TitleUI");
                if (titleUI != null && titleUI.Visible)
                {
                    titleUI.Hide();
                }

                await scriptPlayer.LoadAndPlay(scriptName, startLine);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Started playing script: {scriptName}" + (label != null ? $" from label: {label}" : "")
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to play script: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message)
        {
            return new McpToolResult
            {
                isError = true,
                content = new List<McpContent> { new McpContent { type = "text", text = message } }
            };
        }
    }

    /// <summary>
    /// Stops script playback
    /// </summary>
    [McpTool("stop_player", "Stops the current script playback")]
    public class StopPlayerTool : IMcpTool
    {
        public string Name => "stop_player";
        public string Description => "Stops the currently playing Naninovel script.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema { type = "object" };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
                if (!Engine.Initialized)
                {
                    return ErrorResult("Naninovel engine is not initialized.");
                }

                var scriptPlayer = Engine.GetService<IScriptPlayer>();
                scriptPlayer.Stop();

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = "Script playback stopped" }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to stop player: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message)
        {
            return new McpToolResult
            {
                isError = true,
                content = new List<McpContent> { new McpContent { type = "text", text = message } }
            };
        }
    }
}
