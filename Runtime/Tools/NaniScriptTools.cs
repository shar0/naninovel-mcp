using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Lists all NaniScript files in the project
    /// </summary>
    [McpTool("list_scripts", "Lists all NaniScript files in the project")]
    public class ListScriptsTool : IMcpTool
    {
        public string Name => "list_scripts";
        public string Description => "Lists all .nani script files in the project's Scenarios folder.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["folder"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Optional subfolder to filter (e.g., 'events', 'chapters')"
                    }
                }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
                var scenariosPath = Path.Combine(Application.dataPath, "Scenarios");
                if (!Directory.Exists(scenariosPath))
                {
                    return ErrorResult("Scenarios folder not found at Assets/Scenarios");
                }

                string folder = null;
                if (arguments.TryGetValue("folder", out var folderObj))
                {
                    folder = folderObj?.ToString();
                }

                var searchPath = string.IsNullOrEmpty(folder) ? scenariosPath : Path.Combine(scenariosPath, folder);
                if (!Directory.Exists(searchPath))
                {
                    return ErrorResult($"Folder not found: {folder}");
                }

                var files = Directory.GetFiles(searchPath, "*.nani", SearchOption.AllDirectories);
                var scriptList = new List<ScriptInfo>();

                foreach (var file in files)
                {
                    var relativePath = file.Substring(scenariosPath.Length + 1).Replace("\\", "/");
                    var scriptName = Path.GetFileNameWithoutExtension(file);
                    var lines = File.ReadAllLines(file);
                    
                    scriptList.Add(new ScriptInfo
                    {
                        name = scriptName,
                        path = relativePath,
                        lineCount = lines.Length
                    });
                }

                var result = new ScriptListResult { scripts = scriptList };
                var json = JsonUtility.ToJson(result, true);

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
                return ErrorResult($"Failed to list scripts: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    [Serializable]
    public class ScriptListResult
    {
        public List<ScriptInfo> scripts;
    }

    [Serializable]
    public class ScriptInfo
    {
        public string name;
        public string path;
        public int lineCount;
    }

    /// <summary>
    /// Reads the content of a NaniScript file
    /// </summary>
    [McpTool("read_script", "Reads the content of a NaniScript file")]
    public class ReadScriptTool : IMcpTool
    {
        public string Name => "read_script";
        public string Description => "Reads the full content of a .nani script file.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["path"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Script path relative to Scenarios folder (e.g., 'events/event_day0.nani' or 'event_day0')"
                    },
                    ["startLine"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "Optional start line (1-indexed)"
                    },
                    ["endLine"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "Optional end line (1-indexed, inclusive)"
                    }
                },
                required = new List<string> { "path" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("path", out var pathObj) || string.IsNullOrEmpty(pathObj?.ToString()))
            {
                return ErrorResult("Missing required 'path' argument");
            }

            try
            {
                var scriptPath = NormalizeScriptPath(pathObj.ToString());
                var fullPath = Path.Combine(Application.dataPath, "Scenarios", scriptPath);

                if (!File.Exists(fullPath))
                {
                    return ErrorResult($"Script not found: {scriptPath}");
                }

                var lines = File.ReadAllLines(fullPath);
                int startLine = 1;
                int endLine = lines.Length;

                if (arguments.TryGetValue("startLine", out var startObj))
                    startLine = Math.Max(1, Convert.ToInt32(startObj));
                if (arguments.TryGetValue("endLine", out var endObj))
                    endLine = Math.Min(lines.Length, Convert.ToInt32(endObj));

                var content = string.Join("\n", lines, startLine - 1, endLine - startLine + 1);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"File: {scriptPath}\nLines: {startLine}-{endLine} of {lines.Length}\n\n{content}"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to read script: {ex.Message}");
            }
        }

        private string NormalizeScriptPath(string path)
        {
            path = path.Replace("\\", "/");
            if (!path.EndsWith(".nani"))
                path += ".nani";
            return path;
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Creates or overwrites a NaniScript file
    /// </summary>
    [McpTool("write_script", "Creates or overwrites a NaniScript file")]
    public class WriteScriptTool : IMcpTool
    {
        public string Name => "write_script";
        public string Description => "Creates a new .nani script file or overwrites an existing one.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["path"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Script path relative to Scenarios folder (e.g., 'events/new_event.nani')"
                    },
                    ["content"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Full NaniScript content to write"
                    },
                    ["createBackup"] = new McpPropertySchema
                    {
                        type = "boolean",
                        description = "Create backup of existing file before overwriting (default: true)"
                    }
                },
                required = new List<string> { "path", "content" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("path", out var pathObj) || string.IsNullOrEmpty(pathObj?.ToString()))
                return ErrorResult("Missing required 'path' argument");
            if (!arguments.TryGetValue("content", out var contentObj))
                return ErrorResult("Missing required 'content' argument");

            try
            {
                var scriptPath = NormalizeScriptPath(pathObj.ToString());
                var fullPath = Path.Combine(Application.dataPath, "Scenarios", scriptPath);
                var content = contentObj?.ToString() ?? "";
                bool createBackup = true;

                if (arguments.TryGetValue("createBackup", out var backupObj))
                    createBackup = Convert.ToBoolean(backupObj);

                // Create directory if needed
                var dir = Path.GetDirectoryName(fullPath);
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                // Backup existing file
                bool wasExisting = File.Exists(fullPath);
                if (wasExisting && createBackup)
                {
                    var backupPath = fullPath + ".backup";
                    File.Copy(fullPath, backupPath, true);
                }

                // Write new content
                File.WriteAllText(fullPath, content);

                // Trigger Unity reimport
#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = wasExisting
                                ? $"Script updated: {scriptPath} ({content.Split('\n').Length} lines)"
                                : $"Script created: {scriptPath} ({content.Split('\n').Length} lines)"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to write script: {ex.Message}");
            }
        }

        private string NormalizeScriptPath(string path)
        {
            path = path.Replace("\\", "/");
            if (!path.EndsWith(".nani"))
                path += ".nani";
            return path;
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Modifies specific lines in a NaniScript file
    /// </summary>
    [McpTool("edit_script", "Modifies specific lines in a NaniScript file")]
    public class EditScriptTool : IMcpTool
    {
        public string Name => "edit_script";
        public string Description => "Inserts, replaces, or deletes lines in an existing .nani script file.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["path"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Script path relative to Scenarios folder"
                    },
                    ["operation"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Operation type: 'insert', 'replace', or 'delete'"
                    },
                    ["line"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "Target line number (1-indexed). For 'insert', content is added before this line."
                    },
                    ["endLine"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "End line for multi-line operations (inclusive)"
                    },
                    ["content"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "New content (for 'insert' and 'replace' operations)"
                    }
                },
                required = new List<string> { "path", "operation", "line" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("path", out var pathObj) || string.IsNullOrEmpty(pathObj?.ToString()))
                return ErrorResult("Missing required 'path' argument");
            if (!arguments.TryGetValue("operation", out var opObj) || string.IsNullOrEmpty(opObj?.ToString()))
                return ErrorResult("Missing required 'operation' argument");
            if (!arguments.TryGetValue("line", out var lineObj))
                return ErrorResult("Missing required 'line' argument");

            try
            {
                var scriptPath = NormalizeScriptPath(pathObj.ToString());
                var fullPath = Path.Combine(Application.dataPath, "Scenarios", scriptPath);

                if (!File.Exists(fullPath))
                    return ErrorResult($"Script not found: {scriptPath}");

                var operation = opObj.ToString().ToLower();
                var targetLine = Convert.ToInt32(lineObj);
                var lines = new List<string>(File.ReadAllLines(fullPath));

                int endLine = targetLine;
                if (arguments.TryGetValue("endLine", out var endLineObj))
                    endLine = Convert.ToInt32(endLineObj);

                string content = "";
                if (arguments.TryGetValue("content", out var contentObj))
                    content = contentObj?.ToString() ?? "";

                // Validate line numbers
                if (targetLine < 1 || targetLine > lines.Count + 1)
                    return ErrorResult($"Invalid line number: {targetLine}. File has {lines.Count} lines.");

                switch (operation)
                {
                    case "insert":
                        var newLines = content.Split('\n');
                        lines.InsertRange(targetLine - 1, newLines);
                        break;

                    case "replace":
                        if (endLine > lines.Count)
                            endLine = lines.Count;
                        lines.RemoveRange(targetLine - 1, endLine - targetLine + 1);
                        var replaceLines = content.Split('\n');
                        lines.InsertRange(targetLine - 1, replaceLines);
                        break;

                    case "delete":
                        if (endLine > lines.Count)
                            endLine = lines.Count;
                        lines.RemoveRange(targetLine - 1, endLine - targetLine + 1);
                        break;

                    default:
                        return ErrorResult($"Unknown operation: {operation}. Use 'insert', 'replace', or 'delete'.");
                }

                // Backup and write
                File.Copy(fullPath, fullPath + ".backup", true);
                File.WriteAllLines(fullPath, lines);

#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Script edited: {scriptPath}\nOperation: {operation} at line {targetLine}" +
                                   (endLine != targetLine ? $"-{endLine}" : "") +
                                   $"\nNew total lines: {lines.Count}"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to edit script: {ex.Message}");
            }
        }

        private string NormalizeScriptPath(string path)
        {
            path = path.Replace("\\", "/");
            if (!path.EndsWith(".nani"))
                path += ".nani";
            return path;
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Deletes a NaniScript file
    /// </summary>
    [McpTool("delete_script", "Deletes a NaniScript file")]
    public class DeleteScriptTool : IMcpTool
    {
        public string Name => "delete_script";
        public string Description => "Deletes a .nani script file (moves to backup first).";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["path"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Script path relative to Scenarios folder"
                    }
                },
                required = new List<string> { "path" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("path", out var pathObj) || string.IsNullOrEmpty(pathObj?.ToString()))
                return ErrorResult("Missing required 'path' argument");

            try
            {
                var scriptPath = NormalizeScriptPath(pathObj.ToString());
                var fullPath = Path.Combine(Application.dataPath, "Scenarios", scriptPath);

                if (!File.Exists(fullPath))
                    return ErrorResult($"Script not found: {scriptPath}");

                // Move to backup instead of deleting
                var backupPath = fullPath + ".deleted";
                File.Move(fullPath, backupPath);

                // Delete meta file if exists
                var metaPath = fullPath + ".meta";
                if (File.Exists(metaPath))
                    File.Delete(metaPath);

#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Script deleted: {scriptPath}\nBackup saved as: {scriptPath}.deleted"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to delete script: {ex.Message}");
            }
        }

        private string NormalizeScriptPath(string path)
        {
            path = path.Replace("\\", "/");
            if (!path.EndsWith(".nani"))
                path += ".nani";
            return path;
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }
}
