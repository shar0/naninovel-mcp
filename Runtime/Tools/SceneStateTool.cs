using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Naninovel;
using UnityEngine;

namespace games.nanana.nanimcp.tools
{
    /// <summary>
    /// Gets the current scene state including visible actors
    /// </summary>
    [McpTool("get_scene_state", "Gets the current Naninovel scene state")]
    public class SceneStateTool : IMcpTool
    {
        public string Name => "get_scene_state";
        public string Description => "Gets the current scene state including visible characters, backgrounds, current script info, and player status.";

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
                    return ErrorResult("Naninovel engine is not initialized. Enter Play Mode first.");
                }

                var state = new SceneStateData();

                // Get script player state
                var scriptPlayer = Engine.GetService<IScriptPlayer>();
                if (scriptPlayer != null)
                {
                    state.isPlaying = scriptPlayer.Playing;
                    state.currentScript = scriptPlayer.PlayedScript?.Path;
                    state.currentLine = scriptPlayer.PlayedIndex;
                    state.waitingForInput = scriptPlayer.WaitingForInput;
                }

                // Get visible characters
                var charManager = Engine.GetService<ICharacterManager>();
                if (charManager != null)
                {
                    foreach (var actor in charManager.Actors)
                    {
                        if (!actor.Visible) continue;
                        state.characters.Add(new ActorStateData
                        {
                            id = actor.Id,
                            appearance = actor.Appearance,
                            position = new Vector3Data(actor.Position),
                            scale = new Vector3Data(actor.Scale),
                            rotationZ = GetZRotation(actor.Rotation),
                            visible = actor.Visible,
                            tintColor = ColorToHex(actor.TintColor)
                        });
                    }
                }

                // Get visible backgrounds
                var bgManager = Engine.GetService<IBackgroundManager>();
                if (bgManager != null)
                {
                    foreach (var actor in bgManager.Actors)
                    {
                        if (!actor.Visible) continue;
                        state.backgrounds.Add(new ActorStateData
                        {
                            id = actor.Id,
                            appearance = actor.Appearance,
                            position = new Vector3Data(actor.Position),
                            scale = new Vector3Data(actor.Scale),
                            visible = actor.Visible
                        });
                    }
                }

                var json = JsonUtility.ToJson(state, true);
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
                return ErrorResult($"Failed to get scene state: {ex.Message}");
            }
        }

        private string ColorToHex(Color color)
        {
            return $"#{ColorUtility.ToHtmlStringRGBA(color)}";
        }

        private float GetZRotation(Quaternion q)
        {
            // For 2D actors, typically only Z rotation matters
            if (q == Quaternion.identity) return 0;
            return Mathf.Atan2(2.0f * (q.w * q.z + q.x * q.y), 1.0f - 2.0f * (q.y * q.y + q.z * q.z)) * Mathf.Rad2Deg;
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
    public class SceneStateData
    {
        public bool isPlaying;
        public string currentScript;
        public int currentLine;
        public bool waitingForInput;
        public List<ActorStateData> characters = new List<ActorStateData>();
        public List<ActorStateData> backgrounds = new List<ActorStateData>();
    }

    [Serializable]
    public class ActorStateData
    {
        public string id;
        public string appearance;
        public Vector3Data position;
        public Vector3Data scale;
        public float rotationZ;
        public bool visible;
        public string tintColor;
    }

    [Serializable]
    public class Vector3Data
    {
        public float x, y, z;
        public Vector3Data() { }
        public Vector3Data(Vector3 v) { x = v.x; y = v.y; z = v.z; }
    }
}
