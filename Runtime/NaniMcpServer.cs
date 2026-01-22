using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace games.nanana.nanimcp
{
    /// <summary>
    /// HTTP-based MCP Server with SSE support for Antigravity compatibility
    /// </summary>
    public class NaniMcpServer : IDisposable
    {
        private HttpListener httpListener;
        private CancellationTokenSource cts;
        private readonly McpRegistry registry;
        private readonly int port;
        private readonly object lockObj = new object();

        private int connectedClients = 0;
        
        private static readonly JsonSerializerSettings jsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None
        };

        public bool IsRunning { get; private set; }
        public int Port => port;
        public int ConnectedClients => connectedClients;
        public bool DebugLogging { get; set; }

        public event Action<string> OnLog;
        public event Action<string, string> OnClientConnected;
        public event Action<string> OnClientDisconnected;

        public NaniMcpServer(McpRegistry registry, int port = 6274, bool debugLogging = false)
        {
            this.registry = registry;
            this.port = port;
            this.DebugLogging = debugLogging;
        }

        public async Task StartAsync()
        {
            if (IsRunning) return;

            try
            {
                cts = new CancellationTokenSource();
                httpListener = new HttpListener();
                httpListener.Prefixes.Add($"http://localhost:{port}/");
                httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
                httpListener.Start();
                IsRunning = true;

                Log($"[DEBUG] MCP Server started on http://localhost:{port}");

                // Start accepting connections
                _ = AcceptConnectionsAsync(cts.Token);
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Failed to start server: {ex.Message}");
                IsRunning = false;
            }
        }

        public void Stop()
        {
            cts?.Cancel();
            httpListener?.Stop();
            httpListener?.Close();
            IsRunning = false;
            Log("[DEBUG] Server stopped");
        }

        public void Dispose()
        {
            Stop();
            cts?.Dispose();
        }

        private async Task AcceptConnectionsAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && IsRunning)
            {
                try
                {
                    var context = await httpListener.GetContextAsync();
                    _ = HandleRequestAsync(context, token);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                        Log($"[ERROR] Accept error: {ex.Message}");
                }
            }
        }

        private async Task HandleRequestAsync(HttpListenerContext context, CancellationToken token)
        {
            var request = context.Request;
            var response = context.Response;
            var clientId = Guid.NewGuid().ToString("N").Substring(0, 8);

            try
            {
                // Enable CORS
                response.Headers.Add("Access-Control-Allow-Origin", "*");
                response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
                response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");

                // Handle preflight
                if (request.HttpMethod == "OPTIONS")
                {
                    response.StatusCode = 200;
                    response.Close();
                    return;
                }

                var path = request.Url.AbsolutePath;
                Log($"[DEBUG] {request.HttpMethod} {path}");

                if (request.HttpMethod == "POST")
                {
                    await HandleJsonRpcRequest(context, clientId);
                }
                else if (request.HttpMethod == "GET" && path == "/sse")
                {
                    await HandleSseConnection(context, clientId, token);
                }
                else
                {
                    // Return server info for GET /
                    var info = new { status = "running", version = "0.1.0", tools = registry.Tools.Count };
                    await SendResponse(response, 200, JsonConvert.SerializeObject(info, jsonSettings));
                }
            }
            catch (Exception ex)
            {
                Log($"[ERROR] Request handling error: {ex.Message}");
                try
                {
                    await SendResponse(response, 500, JsonConvert.SerializeObject(new { error = ex.Message }, jsonSettings));
                }
                catch { }
            }
        }

        private async Task HandleJsonRpcRequest(HttpListenerContext context, string clientId)
        {
            var request = context.Request;
            var response = context.Response;

            string body;
            using (var reader = new StreamReader(request.InputStream, Encoding.UTF8))
            {
                body = await reader.ReadToEndAsync();
            }

            Log($"[DEBUG] Request: {body}");

            try
            {
                var jsonRequest = JObject.Parse(body);
                var idToken = jsonRequest["id"]; // Preserve the original type (int or string)
                var method = jsonRequest["method"]?.ToString();
                var @params = jsonRequest["params"] as JObject;

                var resultJson = await ProcessRequest(idToken, method, @params);
                
                Log($"[DEBUG] Response: {resultJson}");
                await SendResponse(response, 200, resultJson);
            }
            catch (Exception ex)
            {
                var errorResponse = JObject.FromObject(new
                {
                    jsonrpc = "2.0",
                    error = new { code = -32700, message = $"Parse error: {ex.Message}" }
                });
                await SendResponse(response, 200, errorResponse.ToString(Formatting.None));
            }
        }

        private async Task HandleSseConnection(HttpListenerContext context, string clientId, CancellationToken token)
        {
            var response = context.Response;
            response.ContentType = "text/event-stream";
            response.Headers.Add("Cache-Control", "no-cache");
            response.Headers.Add("Connection", "keep-alive");

            Interlocked.Increment(ref connectedClients);
            OnClientConnected?.Invoke(clientId, context.Request.RemoteEndPoint?.ToString() ?? "unknown");
            Log($"[DEBUG] SSE client connected: {clientId}");

            try
            {
                using (var writer = new StreamWriter(response.OutputStream, Encoding.UTF8))
                {
                    // Send initial connection event
                    await writer.WriteLineAsync($"event: connected");
                    await writer.WriteLineAsync($"data: {{\"clientId\": \"{clientId}\"}}");
                    await writer.WriteLineAsync();
                    await writer.FlushAsync();

                    // Keep connection alive
                    while (!token.IsCancellationRequested)
                    {
                        await Task.Delay(30000, token);
                        await writer.WriteLineAsync($"event: ping");
                        await writer.WriteLineAsync($"data: {{\"timestamp\": {DateTimeOffset.UtcNow.ToUnixTimeSeconds()}}}");
                        await writer.WriteLineAsync();
                        await writer.FlushAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                    Log($"[WARN] SSE connection closed: {ex.Message}");
            }
            finally
            {
                Interlocked.Decrement(ref connectedClients);
                OnClientDisconnected?.Invoke(clientId);
                Log($"[DEBUG] SSE client disconnected: {clientId}");
            }
        }

        private async Task<string> ProcessRequest(JToken id, string method, JObject @params)
        {
            object result = null;
            object error = null;

            try
            {
                switch (method)
                {
                    case "initialize":
                        result = new
                        {
                            protocolVersion = "2024-11-05",
                            serverInfo = new { name = "nani-mcp", version = "0.1.0" },
                            capabilities = new
                            {
                                tools = new { listChanged = true },
                                resources = new { subscribe = false, listChanged = false }
                            }
                        };
                        break;

                    case "initialized":
                        // Notification, no response needed but we send an empty success
                        result = new { };
                        break;

                    case "tools/list":
                        var tools = new List<object>();
                        foreach (var tool in registry.Tools.Values)
                        {
                            var schema = tool.GetInputSchema();
                            tools.Add(new
                            {
                                name = tool.Name,
                                description = tool.Description,
                                inputSchema = new
                                {
                                    type = schema.type,
                                    properties = schema.properties,
                                    required = schema.required
                                }
                            });
                        }
                        result = new { tools };
                        break;

                    case "tools/call":
                        var toolName = @params?["name"]?.ToString();
                        var arguments = @params?["arguments"]?.ToObject<Dictionary<string, object>>();
                        result = await ExecuteTool(toolName, arguments ?? new Dictionary<string, object>());
                        break;

                    case "resources/list":
                        result = new { resources = new List<object>() };
                        break;

                    case "ping":
                        result = new { };
                        break;

                    default:
                        error = new { code = -32601, message = $"Method not found: {method}" };
                        break;
                }
            }
            catch (Exception ex)
            {
                error = new { code = -32603, message = ex.Message };
            }

            // Build response using JObject to preserve id type
            var response = new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id
            };

            if (error != null)
            {
                response["error"] = JObject.FromObject(error);
            }
            else
            {
                response["result"] = JObject.FromObject(result);
            }

            return response.ToString(Formatting.None);
        }

        private async Task<object> ExecuteTool(string name, Dictionary<string, object> arguments)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new Exception("Missing tool name");
            }

            if (!registry.Tools.TryGetValue(name, out var tool))
            {
                throw new Exception($"Unknown tool: {name}");
            }

            Log($"[DEBUG] Executing tool: {name}");
            var toolResult = await tool.ExecuteAsync(arguments);
            
            // Convert to anonymous object for proper serialization
            var content = new List<object>();
            foreach (var c in toolResult.content)
            {
                if (c.type == "image")
                {
                    content.Add(new { type = c.type, data = c.data, mimeType = c.mimeType });
                }
                else
                {
                    content.Add(new { type = c.type, text = c.text });
                }
            }

            return new { content, isError = toolResult.isError };
        }

        private async Task SendResponse(HttpListenerResponse response, int statusCode, string body)
        {
            response.StatusCode = statusCode;
            response.ContentType = "application/json";
            
            var buffer = Encoding.UTF8.GetBytes(body);
            response.ContentLength64 = buffer.Length;
            
            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            response.Close();
        }

        private void Log(string message)
        {
            if (!DebugLogging && message.StartsWith("[DEBUG]")) return;

            Debug.Log($"[NaniMCP] {message}");
            OnLog?.Invoke(message);
        }
    }
}
