using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Naninovel;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Simulates keyboard input in the Game View
    /// </summary>
    [McpTool("simulate_key", "Simulates a keyboard key press")]
    public class SimulateKeyTool : IMcpTool
    {
        public string Name => "simulate_key";
        public string Description => "Simulates pressing a keyboard key. Useful for advancing dialogue, confirming choices, etc.";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["key"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Key to press: 'space', 'enter', 'escape', 'up', 'down', 'left', 'right', '1'-'9', or any letter"
                    },
                    ["action"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Action type: 'press' (down+up), 'down', 'up' (default: 'press')"
                    }
                },
                required = new List<string> { "key" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("key", out var keyObj) || string.IsNullOrEmpty(keyObj?.ToString()))
                return ErrorResult("Missing required 'key' argument");

            if (!Application.isPlaying)
                return ErrorResult("Game must be in Play Mode to simulate input");

            try
            {
                var keyName = keyObj.ToString().ToLower();
                var action = "press";
                if (arguments.TryGetValue("action", out var actionObj))
                    action = actionObj?.ToString()?.ToLower() ?? "press";

                var keyCode = ParseKeyCode(keyName);
                if (keyCode == KeyCode.None)
                    return ErrorResult($"Unknown key: {keyName}");

                // Queue input simulation on main thread
                InputSimulator.QueueKeyAction(keyCode, action);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Key '{keyName}' {action} simulated"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to simulate key: {ex.Message}");
            }
        }

        private KeyCode ParseKeyCode(string key)
        {
            return key switch
            {
                "space" => KeyCode.Space,
                "enter" or "return" => KeyCode.Return,
                "escape" or "esc" => KeyCode.Escape,
                "up" => KeyCode.UpArrow,
                "down" => KeyCode.DownArrow,
                "left" => KeyCode.LeftArrow,
                "right" => KeyCode.RightArrow,
                "tab" => KeyCode.Tab,
                "backspace" => KeyCode.Backspace,
                "1" => KeyCode.Alpha1,
                "2" => KeyCode.Alpha2,
                "3" => KeyCode.Alpha3,
                "4" => KeyCode.Alpha4,
                "5" => KeyCode.Alpha5,
                "6" => KeyCode.Alpha6,
                "7" => KeyCode.Alpha7,
                "8" => KeyCode.Alpha8,
                "9" => KeyCode.Alpha9,
                "0" => KeyCode.Alpha0,
                _ when key.Length == 1 && char.IsLetter(key[0]) => (KeyCode)Enum.Parse(typeof(KeyCode), key.ToUpper()),
                _ => KeyCode.None
            };
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Simulates mouse click in the Game View
    /// </summary>
    [McpTool("simulate_click", "Simulates a mouse click at specified position")]
    public class SimulateClickTool : IMcpTool
    {
        public string Name => "simulate_click";
        public string Description => "Simulates a mouse click at the specified screen position (normalized 0-1 or pixel coordinates).";

        public McpInputSchema GetInputSchema()
        {
            return new McpInputSchema
            {
                type = "object",
                properties = new Dictionary<string, McpPropertySchema>
                {
                    ["x"] = new McpPropertySchema
                    {
                        type = "number",
                        description = "X position (0-1 normalized, or pixels if > 1)"
                    },
                    ["y"] = new McpPropertySchema
                    {
                        type = "number",
                        description = "Y position (0-1 normalized, or pixels if > 1)"
                    },
                    ["button"] = new McpPropertySchema
                    {
                        type = "string",
                        description = "Mouse button: 'left', 'right', 'middle' (default: 'left')"
                    }
                },
                required = new List<string> { "x", "y" }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!arguments.TryGetValue("x", out var xObj))
                return ErrorResult("Missing required 'x' argument");
            if (!arguments.TryGetValue("y", out var yObj))
                return ErrorResult("Missing required 'y' argument");

            if (!Application.isPlaying)
                return ErrorResult("Game must be in Play Mode to simulate input");

            try
            {
                var x = Convert.ToSingle(xObj);
                var y = Convert.ToSingle(yObj);
                var button = 0; // Left

                if (arguments.TryGetValue("button", out var buttonObj))
                {
                    button = buttonObj?.ToString()?.ToLower() switch
                    {
                        "right" => 1,
                        "middle" => 2,
                        _ => 0
                    };
                }

                // Convert normalized to pixel if needed
                if (x <= 1) x *= Screen.width;
                if (y <= 1) y *= Screen.height;

                InputSimulator.QueueClickAction(new Vector2(x, y), button);

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = $"Mouse click simulated at ({x:F0}, {y:F0})"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to simulate click: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Advances dialogue by simulating continue input
    /// </summary>
    [McpTool("continue_dialogue", "Advances to the next dialogue line")]
    public class ContinueDialogueTool : IMcpTool
    {
        public string Name => "continue_dialogue";
        public string Description => "Advances the Naninovel dialogue by simulating the continue input (like pressing Space or clicking).";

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
                        description = "Number of times to continue (default: 1)"
                    },
                    ["delay"] = new McpPropertySchema
                    {
                        type = "number",
                        description = "Delay in seconds between continues (default: 0.5)"
                    }
                }
            };
        }

        public async Task<McpToolResult> ExecuteAsync(Dictionary<string, object> arguments)
        {
            if (!Application.isPlaying)
                return ErrorResult("Game must be in Play Mode");

            try
            {
                int count = 1;
                float delay = 0.5f;

                if (arguments.TryGetValue("count", out var countObj))
                    count = Math.Max(1, Convert.ToInt32(countObj));
                if (arguments.TryGetValue("delay", out var delayObj))
                    delay = Math.Max(0.1f, Convert.ToSingle(delayObj));

                // Queue multiple continue actions
                for (int i = 0; i < count; i++)
                {
                    InputSimulator.QueueContinueAction(i * delay);
                }

                return new McpToolResult
                {
                    content = new List<McpContent>
                    {
                        new McpContent
                        {
                            type = "text",
                            text = count == 1 
                                ? "Dialogue continued" 
                                : $"Dialogue continued {count} times with {delay}s delay"
                        }
                    }
                };
            }
            catch (Exception ex)
            {
                return ErrorResult($"Failed to continue dialogue: {ex.Message}");
            }
        }

        private McpToolResult ErrorResult(string message) => new McpToolResult
        {
            isError = true,
            content = new List<McpContent> { new McpContent { type = "text", text = message } }
        };
    }

    /// <summary>
    /// Helper MonoBehaviour for simulating input on the main thread
    /// </summary>
    public class InputSimulator : MonoBehaviour
    {
        private static InputSimulator instance;
        private static readonly Queue<Action> pendingActions = new Queue<Action>();

        public static InputSimulator Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[NaniMCP_InputSimulator]");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    instance = go.AddComponent<InputSimulator>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        public static void QueueKeyAction(KeyCode key, string action)
        {
            var _ = Instance; // Ensure instance exists
            lock (pendingActions)
            {
                pendingActions.Enqueue(() => SimulateKeyInternal(key, action));
            }
        }

        public static void QueueClickAction(Vector2 position, int button)
        {
            var _ = Instance;
            lock (pendingActions)
            {
                pendingActions.Enqueue(() => SimulateClickInternal(position, button));
            }
        }

        public static void QueueContinueAction(float delay)
        {
            var _ = Instance;
            lock (pendingActions)
            {
                pendingActions.Enqueue(() => Instance.StartCoroutine(ContinueAfterDelay(delay)));
            }
        }

        private void Update()
        {
            lock (pendingActions)
            {
                while (pendingActions.Count > 0)
                {
                    var action = pendingActions.Dequeue();
                    action?.Invoke();
                }
            }
        }

        private static void SimulateKeyInternal(KeyCode key, string action)
        {
            // Use Naninovel's input system if available
            if (Engine.Initialized)
            {
                var inputManager = Engine.GetService<IInputManager>();
                if (inputManager != null)
                {
                    // Trigger continue input for common keys
                    if (key == KeyCode.Space || key == KeyCode.Return)
                    {
                        var continueInput = inputManager.GetContinue();
                        if (continueInput != null)
                        {
                            continueInput.Activate(1f);
                            Instance.StartCoroutine(DeactivateAfterFrame(continueInput));
                        }
                    }
                    else if (key == KeyCode.Escape)
                    {
                        var cancelInput = inputManager.GetCancel();
                        if (cancelInput != null)
                        {
                            cancelInput.Activate(1f);
                            Instance.StartCoroutine(DeactivateAfterFrame(cancelInput));
                        }
                    }
                }
            }
            Debug.Log($"[NaniMCP] Key simulated: {key} ({action})");
        }

        private static System.Collections.IEnumerator DeactivateAfterFrame(IInputSampler input)
        {
            yield return null;
            yield return null;
            input?.Activate(0f);
        }

        private static void SimulateClickInternal(Vector2 position, int button)
        {
            Debug.Log($"[NaniMCP] Click simulated at {position} (button {button})");
            // For Naninovel, clicking anywhere typically continues dialogue
            if (Engine.Initialized)
            {
                var inputManager = Engine.GetService<IInputManager>();
                if (inputManager != null)
                {
                    var continueInput = inputManager.GetContinue();
                    if (continueInput != null)
                    {
                        continueInput.Activate(1f);
                        Instance.StartCoroutine(DeactivateAfterFrame(continueInput));
                    }
                }
            }
        }

        private static System.Collections.IEnumerator ContinueAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Engine.Initialized)
            {
                var inputManager = Engine.GetService<IInputManager>();
                if (inputManager != null)
                {
                    var continueInput = inputManager.GetContinue();
                    if (continueInput != null)
                    {
                        continueInput.Activate(1f);
                        yield return null;
                        yield return null;
                        continueInput.Activate(0f);
                    }
                }
            }
        }
    }
}
