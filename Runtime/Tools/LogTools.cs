using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Gets console logs from Unity
    /// </summary>
    [McpTool("get_console_logs", "Gets recent console logs from Unity")]
    public class GetConsoleLogsTool : IMcpTool
    {
        public string Name => "get_console_logs";
        public string Description => "Returns recent console logs, useful for debugging and checking for errors.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["count"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "Number of recent logs to retrieve (default: 50, max: 100)"
                    },
                    ["minLevel"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Minimum log level to include: 'Info', 'Warning', 'Error', 'Exception' (default: 'Info')"
                    }
                }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
                int count = 50;
                if (arguments.TryGetValue("count", out var countObj))
                {
                    count = Convert.ToInt32(countObj);
                }

                string minLevel = "Info";
                if (arguments.TryGetValue("minLevel", out var levelObj))
                {
                    minLevel = levelObj?.ToString();
                }

                var logs = NaniMcpManager.GetLogs(count, minLevel);
                
                var result = new { logs };
                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = Newtonsoft.Json.JsonConvert.SerializeObject(result) }
                    }
                };
            }
            catch (Exception ex)
            {
                return new McpToolResult
                {
                    isError = true,
                    content = new List<McpContent> { new McpContent { type = "text", text = $"Failed to get logs: {ex.Message}" } }
                };
            }
        }
    }
}
