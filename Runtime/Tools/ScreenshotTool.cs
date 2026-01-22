using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Captures the current Game View and returns a base64-encoded PNG image.
    /// This is the core visual feedback tool for AI assistants.
    /// </summary>
    [McpTool("capture_screenshot", "Captures the current Unity Game View as a PNG image")]
    public class ScreenshotTool : IMcpTool
    {
        public string Name => "capture_screenshot";
        public string Description => "Captures the current Unity Game View as a base64-encoded PNG image for visual verification of Naninovel scenes.";

        private static TaskCompletionSource<Texture2D> pendingCapture;
        private static int captureWidth;
        private static int captureHeight;

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["width"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "Screenshot width in pixels (default: 854)",
                        @default = 854
                    },
                    ["height"] = new McpPropertySchema
                    {
                        type = "integer",
                        description = "Screenshot height in pixels (default: 480)",
                        @default = 480
                    }
                }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            int width = 854;
            int height = 480;

            if (arguments.TryGetValue("width", out var w))
                width = Convert.ToInt32(w);
            if (arguments.TryGetValue("height", out var h))
                height = Convert.ToInt32(h);

            try
            {
                var texture = await CaptureGameViewAsync(width, height);
                var png = texture.EncodeToPNG();
                var base64 = Convert.ToBase64String(png);
                UnityEngine.Object.DestroyImmediate(texture);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "image",
                            data = base64,
                            mimeType = "image/png"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return new McpToolResult
                {
                    isError = true,
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Screenshot capture failed: {ex.Message}"
                        }
                    }
                };
            }
        }

        private static Task<Texture2D> CaptureGameViewAsync(int width, int height)
        {
            pendingCapture = new TaskCompletionSource<Texture2D>();
            captureWidth = width;
            captureHeight = height;

            // Queue the capture to run on the main thread during EndOfFrame
            ScreenshotCaptureHelper.Instance.QueueCapture(CompleteCapture);

            return pendingCapture.Task;
        }

        private static void CompleteCapture()
        {
            try
            {
                // Method 3: ReadPixels directly from the backbuffer.
                // This is the most reliable way to capture exactly what is on screen,
                // including Screen Space Overlay UI, which Camera.Render() misses.
                // We are already inside WaitForEndOfFrame.

                int width = Screen.width;
                int height = Screen.height;

                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                // Read the screen pixels into the texture
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();

                pendingCapture.SetResult(texture);
            }
            catch (Exception ex)
            {
                pendingCapture.SetException(ex);
            }
        }
    }

    /// <summary>
    /// MonoBehaviour helper for capturing screenshots at end of frame
    /// </summary>
    public class ScreenshotCaptureHelper : MonoBehaviour
    {
        private static ScreenshotCaptureHelper instance;
        public static ScreenshotCaptureHelper Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[NaniMCP_ScreenshotHelper]");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    instance = go.AddComponent<ScreenshotCaptureHelper>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        private Action pendingCapture;

        public void QueueCapture(Action onCapture)
        {
            pendingCapture = onCapture;
            StartCoroutine(CaptureCoroutine());
        }

        private System.Collections.IEnumerator CaptureCoroutine()
        {
            yield return new WaitForEndOfFrame();
            pendingCapture?.Invoke();
            pendingCapture = null;
        }
    }
}
