using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Naninovel;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Gets all custom variables
    /// </summary>
    [McpTool("get_variables", "Gets all Naninovel custom variables")]
    public class GetVariablesTool : IMcpTool
    {
        public string Name => "get_variables";
        public string Description => "Gets all custom variables and their current values from the Naninovel engine.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["filter"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Optional prefix filter (e.g., 'int_' to get only integer variables)"
                    }
                }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            try
            {
                if (!Engine.Initialized)
                {
                    return ErrorResult("Naninovel engine is not initialized. Enter Play Mode first.");
                }

                var variableManager = Engine.GetService<ICustomVariableManager>();
                if (variableManager == null)
                {
                    return ErrorResult("Variable manager not available");
                }

                string filter = null;
                if (arguments.TryGetValue("filter", out var filterObj))
                {
                    filter = filterObj?.ToString();
                }

                var variables = new Dictionary<string, string>();
                foreach (var variable in variableManager.Variables)
                {
                    if (!string.IsNullOrEmpty(filter) && !variable.Name.StartsWith(filter))
                        continue;
                    variables[variable.Name] = variable.Value.ToString();
                }

                var result = new VariablesResultData { variables = variables };
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented);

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
                return ErrorResult($"Failed to get variables: {ex.Message}");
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

    [Serializable]
    public class VariablesResultData
    {
        public Dictionary<string, string> variables;
    }

    /// <summary>
    /// Sets a custom variable
    /// </summary>
    [McpTool("set_variable", "Sets a Naninovel custom variable")]
    public class SetVariableTool : IMcpTool
    {
        public string Name => "set_variable";
        public string Description => "Sets a custom variable value in the Naninovel engine.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["name"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Variable name (e.g., 'int_love', 'str_cloth_type')"
                    },
                    ["value"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Value to set"
                    }
                },
                required = new List<string> { "name", "value" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("name", out var nameObj) || string.IsNullOrEmpty(nameObj?.ToString()))
            {
                return ErrorResult("Missing required 'name' argument");
            }

            if (!arguments.TryGetValue("value", out var valueObj))
            {
                return ErrorResult("Missing required 'value' argument");
            }

            var name = nameObj.ToString();
            var value = valueObj?.ToString() ?? "";

            try
            {
                if (!Engine.Initialized)
                {
                    return ErrorResult("Naninovel engine is not initialized. Enter Play Mode first.");
                }

                var variableManager = Engine.GetService<ICustomVariableManager>();
                if (variableManager == null)
                {
                    return ErrorResult("Variable manager not available");
                }

                variableManager.TrySetVariableValue(name, value);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent { type = "text", text = $"Variable '{name}' set to '{value}'" }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to set variable: {ex.Message}");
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
