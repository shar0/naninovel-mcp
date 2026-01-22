using System;
using System.Collections.Generic;
using UnityEngine;

namespace games.nanana.nanimcp
{
    /// <summary>
    /// MCP JSON-RPC 2.0 Request
    /// </summary>
    [Serializable]
    public class McpRequest
    {
        public string jsonrpc = "2.0";
        public string id;
        public string method;
        public McpParams @params;
    }

    [Serializable]
    public class McpParams
    {
        public string name;
        public string uri;
        public Dictionary<string, object> arguments;
    }

    /// <summary>
    /// MCP JSON-RPC 2.0 Response
    /// </summary>
    [Serializable]
    public class McpResponse
    {
        public string jsonrpc = "2.0";
        public string id;
        public object result;
        public McpError error;

        public static McpResponse Success(string id, object result)
        {
            return new McpResponse { id = id, result = result };
        }

        public static McpResponse Error(string id, int code, string message)
        {
            return new McpResponse
            {
                id = id,
                error = new McpError { code = code, message = message }
            };
        }
    }

    [Serializable]
    public class McpError
    {
        public int code;
        public string message;
        public object data;
    }

    /// <summary>
    /// MCP Initialize Result
    /// </summary>
    [Serializable]
    public class McpInitializeResult
    {
        public string protocolVersion = "2024-11-05";
        public McpCapabilities capabilities = new McpCapabilities();
        public McpServerInfo serverInfo = new McpServerInfo();
    }

    [Serializable]
    public class McpCapabilities
    {
        public McpToolsCapability tools = new McpToolsCapability();
        public McpResourcesCapability resources = new McpResourcesCapability();
    }

    [Serializable]
    public class McpToolsCapability
    {
        public bool listChanged = false;
    }

    [Serializable]
    public class McpResourcesCapability
    {
        public bool subscribe = false;
        public bool listChanged = false;
    }

    [Serializable]
    public class McpServerInfo
    {
        public string name = "nani-mcp";
        public string version = "0.1.0";
    }

    /// <summary>
    /// MCP Tool Definition
    /// </summary>
    [Serializable]
    public class McpToolDefinition
    {
        public string name;
        public string description;
        public McpInputSchema inputSchema = new McpInputSchema();
    }

    [Serializable]
    public class McpInputSchema
    {
        public string type = "object";
        public Dictionary<string, McpPropertySchema> properties = new Dictionary<string, McpPropertySchema>();
        public List<string> required = new List<string>();
    }

    [Serializable]
    public class McpPropertySchema
    {
        public string type;
        public string description;
        public object @default;
    }

    /// <summary>
    /// MCP Tool Call Result
    /// </summary>
    [Serializable]
    public class McpToolResult
    {
        public List<McpContent> content = new List<McpContent>();
        public bool isError = false;
    }

    [Serializable]
    public class McpContent
    {
        public string type; // "text" or "image"
        public string text;
        public string data;     // base64 for images
        public string mimeType; // e.g., "image/png"
    }

    /// <summary>
    /// MCP Resource Definition
    /// </summary>
    [Serializable]
    public class McpResourceDefinition
    {
        public string uri;
        public string name;
        public string description;
        public string mimeType;
    }

    [Serializable]
    public class McpResourceResult
    {
        public List<McpResourceContent> contents = new List<McpResourceContent>();
    }

    [Serializable]
    public class McpResourceContent
    {
        public string uri;
        public string mimeType;
        public string text;
        public string blob; // base64
    }

    /// <summary>
    /// MCP Tools List Result
    /// </summary>
    [Serializable]
    public class McpToolsListResult
    {
        public List<McpToolDefinition> tools = new List<McpToolDefinition>();
    }

    /// <summary>
    /// MCP Resources List Result
    /// </summary>
    [Serializable]
    public class McpResourcesListResult
    {
        public List<McpResourceDefinition> resources = new List<McpResourceDefinition>();
    }
}
