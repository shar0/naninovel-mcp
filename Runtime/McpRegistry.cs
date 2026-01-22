using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace games.nanana.nanimcp
{
    /// <summary>
    /// Attribute to mark a class as an MCP Tool
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class McpToolAttribute : Attribute
    {
        public string Name { get; }
        public string Description { get; }

        public McpToolAttribute(string name, string description = "")
        {
            Name = name;
            Description = description;
        }
    }

    /// <summary>
    /// Attribute to mark a class as an MCP Resource provider
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class McpResourceAttribute : Attribute
    {
        public string UriPrefix { get; }
        public string Description { get; }

        public McpResourceAttribute(string uriPrefix, string description = "")
        {
            UriPrefix = uriPrefix;
            Description = description;
        }
    }

    /// <summary>
    /// Interface for MCP Tools
    /// </summary>
    public interface IMcpTool
    {
        string Name { get; }
        string Description { get; }
        McpInputSchema GetInputSchema();
        Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments);
    }

    /// <summary>
    /// Interface for MCP Resource providers
    /// </summary>
    public interface IMcpResource
    {
        string UriPrefix { get; }
        List<McpResourceDefinition> ListResources();
        Task<McpResourceResult> ReadResourceAsync(string uri);
    }

    /// <summary>
    /// Registry for MCP tools and resources
    /// </summary>
    public class McpRegistry
    {
        private readonly Dictionary<string, IMcpTool> tools = new Dictionary<string, IMcpTool>();
        private readonly List<IMcpResource> resources = new List<IMcpResource>();

        public IReadOnlyDictionary<string, IMcpTool> Tools => tools;
        public IReadOnlyList<IMcpResource> Resources => resources;

        public void RegisterTool(IMcpTool tool)
        {
            if (tool == null) return;
            tools[tool.Name] = tool;
            UnityEngine.Debug.Log($"[NaniMCP] Registered tool: {tool.Name}");
        }

        public void RegisterResource(IMcpResource resource)
        {
            if (resource == null) return;
            resources.Add(resource);
            UnityEngine.Debug.Log($"[NaniMCP] Registered resource: {resource.UriPrefix}");
        }

        public IMcpTool GetTool(string name)
        {
            return tools.TryGetValue(name, out var tool) ? tool : null;
        }

        public IMcpResource GetResourceProvider(string uri)
        {
            foreach (var resource in resources)
            {
                if (uri.StartsWith(resource.UriPrefix))
                    return resource;
            }
            return null;
        }

        public McpToolsListResult GetToolsList()
        {
            var result = new McpToolsListResult();
            foreach (var tool in tools.Values)
            {
                result.tools.Add(new McpToolDefinition
                {
                    name = tool.Name,
                    description = tool.Description,
                    inputSchema = tool.GetInputSchema()
                });
            }
            return result;
        }

        public McpResourcesListResult GetResourcesList()
        {
            var result = new McpResourcesListResult();
            foreach (var resource in resources)
            {
                result.resources.AddRange(resource.ListResources());
            }
            return result;
        }

        public void Clear()
        {
            tools.Clear();
            resources.Clear();
        }
    }
}
