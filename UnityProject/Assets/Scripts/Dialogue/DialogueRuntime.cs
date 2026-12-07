using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Valley.Dialogue
{
    public class DialogueManager : MonoBehaviour
    {
        public AiChatClient chat;
        public PortraitSwitcher portraits;
        public string characterId = "iris";

        public void Speak(string playerLine)
        {
            if (chat == null) return;
            chat.Ask(characterId, playerLine, reply =>
            {
                if (portraits != null) portraits.Show(characterId, reply.emotion);
                Debug.Log(characterId + " [" + reply.emotion + "]: " + reply.text);
            });
        }
    }

    public class PortraitSwitcher : MonoBehaviour
    {
        public UnityEngine.UI.Image target;
        public string portraitFolder = "Portraits";
        static readonly string[] Emotions = { "neutral", "happy", "sad", "angry", "surprised", "shy" };

        public void Show(string characterId, string emotion)
        {
            if (string.IsNullOrEmpty(emotion) || Array.IndexOf(Emotions, emotion) < 0)
                emotion = "neutral";
            var sprite = Resources.Load<Sprite>(portraitFolder + "/" + characterId + "_" + emotion);
            if (sprite == null)
            {
                Debug.LogWarning("MISSING portrait " + characterId + "_" + emotion + " — using neutral if present.");
                sprite = Resources.Load<Sprite>(portraitFolder + "/" + characterId + "_neutral");
                emotion = "neutral";
            }
            if (target != null && sprite != null) target.sprite = sprite;
        }
    }

    [Serializable]
    public class DialogueReply
    {
        public string text;
        public string emotion;
    }

    public class AiChatClient : MonoBehaviour
    {
        [Tooltip("OpenAI-compatible chat completions URL. Empty = scripted fallback only.")]
        public string endpoint = "";
        public int maxTokens = 80;
        public float timeoutSeconds = 8f;
        readonly Dictionary<string, int> affection = new Dictionary<string, int>();

        public void Ask(string characterId, string playerLine, Action<DialogueReply> done)
        {
            var persona = ReadStreaming(characterId, "ai_persona.md");
            var memory = ReadStreaming(characterId, "memory_schema.json");
            var data = ReadStreaming(characterId, "character.json");
            if (string.IsNullOrEmpty(endpoint))
            {
                done(Fallback(data, playerLine));
                TouchMemory(characterId, playerLine);
                return;
            }
            StartCoroutine(Post(persona, memory, playerLine, data, characterId, done));
        }

        System.Collections.IEnumerator Post(string persona, string memory, string playerLine, string data, string id, Action<DialogueReply> done)
        {
            var payload = "{\"model\":\"local\",\"max_tokens\":" + maxTokens +
                ",\"messages\":[{\"role\":\"system\",\"content\":" + Json(persona + "\nMEMORY:\n" + memory) +
                "},{\"role\":\"user\",\"content\":" + Json(playerLine) + "}]}";
            using (var req = new UnityEngine.Networking.UnityWebRequest(endpoint, "POST"))
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(payload);
                req.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bytes);
                req.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = Mathf.CeilToInt(timeoutSeconds);
                yield return req.SendWebRequest();
                if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    done(Fallback(data, playerLine));
                    yield break;
                }
                var reply = ParseModel(req.downloadHandler.text);
                if (reply == null) reply = Fallback(data, playerLine);
                TouchMemory(id, playerLine);
                done(reply);
            }
        }

        static DialogueReply ParseModel(string body)
        {
            var marker = "\"content\":";
            var i = body.IndexOf(marker, StringComparison.Ordinal);
            if (i < 0) return TryJson(body);
            var slice = body.Substring(i + marker.Length).TrimStart();
            if (!slice.StartsWith("\"")) return TryJson(body);
            var sb = new System.Text.StringBuilder();
            for (int c = 1; c < slice.Length; c++)
            {
                if (slice[c] == '"' && slice[c - 1] != '\\') break;
                sb.Append(slice[c]);
            }
            var text = sb.ToString().Replace("\\n", "").Replace("\\\"", "\"");
            return TryJson(text);
        }

        static DialogueReply TryJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var start = json.IndexOf('{');
            var end = json.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            try
            {
                var reply = JsonUtility.FromJson<DialogueReply>(json.Substring(start, end - start + 1));
                if (reply == null || string.IsNullOrEmpty(reply.text)) return null;
                reply.emotion = Normalize(reply.emotion);
                return reply;
            }
            catch (Exception) { return null; }
        }

        static string Normalize(string emotion)
        {
            switch (emotion)
            {
                case "happy": case "sad": case "angry": case "surprised": case "shy": case "neutral":
                    return emotion;
                default: return "neutral";
            }
        }

        static DialogueReply Fallback(string characterJson, string playerLine)
        {
            var emotion = Guess(playerLine);
            var text = "I'm here.";
            var key = "\"" + emotion + "\":";
            var i = characterJson.IndexOf(key, StringComparison.Ordinal);
            if (i >= 0)
            {
                var q1 = characterJson.IndexOf('"', i + key.Length);
                var q2 = characterJson.IndexOf('"', q1 + 1);
                if (q1 >= 0 && q2 > q1) text = characterJson.Substring(q1 + 1, q2 - q1 - 1);
            }
            return new DialogueReply { text = text, emotion = emotion };
        }

        static string Guess(string line)
        {
            var s = (line ?? "").ToLowerInvariant();
            if (s.Contains("love") || s.Contains("thanks") || s.Contains("great") || s.Contains("happy")) return "happy";
            if (s.Contains("sad") || s.Contains("sorry") || s.Contains("miss")) return "sad";
            if (s.Contains("hate") || s.Contains("cheat") || s.Contains("torn")) return "angry";
            if (s.Contains("wow") || s.Contains("marry") || s.Contains("surprise")) return "surprised";
            if (s.Contains("pretty") || s.Contains("secret") || s.Contains("shy")) return "shy";
            return "neutral";
        }

        void TouchMemory(string id, string line)
        {
            if (!affection.ContainsKey(id)) affection[id] = 8;
            affection[id] = Mathf.Clamp(affection[id] + (string.IsNullOrEmpty(line) ? 0 : 1), 0, 100);
        }

        static string ReadStreaming(string id, string file)
        {
            var path = Path.Combine(Application.streamingAssetsPath, "Characters", id, file);
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }

        static string Json(string s)
        {
            return "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "") + "\"";
        }
    }
}
