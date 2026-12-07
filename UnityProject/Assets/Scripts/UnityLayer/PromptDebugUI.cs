using System;
using System.Collections.Generic;
using UnityEngine;
using Valley.AI;
using Valley.Prompt;

namespace Valley.UnityLayer
{
    /// <summary>
    /// The minimal prompt UI (docs/UI_TOUCH.md): a list of prompts, one text box, pause/resume. No other buttons.
    /// Built with IMGUI so it needs NO scene setup, prefabs or packages: add it next to PromptController and run on the iPad.
    /// KNOWN LIMIT: this is a debug UI. Replace it with a TextMeshPro screen before shipping (docs/UI_TOUCH.md).
    /// UNVERIFIED: never run in Unity.
    /// </summary>
    public sealed class PromptDebugUI : MonoBehaviour
    {
        [SerializeField] private PromptController controller;
        [SerializeField] private GameBootstrap game;
        [SerializeField] private AiController ai;

        private string text = string.Empty;
        private string editingId;
        private string message = string.Empty;
        private Vector2 scroll;
        private Action pending;          // button actions run at the next Layout event: changing the list mid-draw breaks IMGUI
        private GUIStyle label, small, button, field;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<PromptController>();
            if (game == null) game = GetComponent<GameBootstrap>();
            if (ai == null) ai = GetComponent<AiController>();
        }

        private void OnGUI()
        {
            if (controller == null || !controller.IsReady) return;
            if (Event.current.type == EventType.Layout && pending != null) { Action a = pending; pending = null; a(); }

            float s = Mathf.Max(1f, Screen.height / 640f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            EnsureStyles();

            GUILayout.BeginArea(new Rect(8f, 8f, w - 16f, h - 16f));
            DrawHeader();
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            var snapshot = new List<PlayerPrompt>(controller.Queue.All);
            for (int i = 0; i < snapshot.Count; i++) DrawPrompt(snapshot[i]);
            if (snapshot.Count == 0) GUILayout.Label("Write what you want done. For example: bake a cake and give it to Jasmine.", small);
            GUILayout.EndScrollView();
            DrawAiStatus();
            DrawInput();
            GUILayout.EndArea();
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            if (game != null && game.State != null)
            {
                var c = game.State.Clock;
                GUILayout.Label("Day " + c.Day + " " + c.Season + "   " + (c.MinuteOfDay / 60).ToString("00") + ":" + (c.MinuteOfDay % 60).ToString("00") +
                                "   Gold " + game.State.Gold, label);
            }
            GUILayout.FlexibleSpace();
            if (ai != null && ai.IsReady && GUILayout.Button("Power: " + ai.Profile, button, GUILayout.Width(190f)))
            {
                PowerProfile next = (PowerProfile)(((int)ai.Profile + 1) % 3);
                pending = () => ai.Profile = next;
            }
            if (GUILayout.Button(controller.IsPaused ? "Resume" : "Pause", button, GUILayout.Width(110f)))
            {
                bool to = !controller.IsPaused;
                pending = () => controller.SetPaused(to);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawPrompt(PlayerPrompt p)
        {
            string id = p.Id;
            GUILayout.BeginVertical(GUI.skin.box);
            string mark = p.Status == PromptStatus.Active ? ">" : p.Status == PromptStatus.Queued ? "-" :
                          p.Status == PromptStatus.Draft ? "?" : p.Status == PromptStatus.Done ? "ok" : "x";
            string shown = p.Status == PromptStatus.Draft ? p.RawText : (string.IsNullOrEmpty(p.OptimizedText) ? p.RawText : p.OptimizedText);
            GUILayout.Label("[" + mark + "] " + shown, label);

            if (p.Status == PromptStatus.Active)
                GUILayout.Label(Mathf.RoundToInt(p.Progress * 100f) + "%   " + p.LastNote, small);
            else if (p.Status == PromptStatus.Failed)
                GUILayout.Label(string.IsNullOrEmpty(p.LastResult) ? "Could not finish: " + p.LastNote : p.LastResult, small);
            else if (p.Status == PromptStatus.Done && !string.IsNullOrEmpty(p.LastResult))
                GUILayout.Label(p.LastResult, small);
            else if (p.Status == PromptStatus.Draft)
            {
                GUILayout.Label("Not sure what you mean. Tap one:", small);
                for (int i = 0; i < p.Suggestions.Count; i++)
                {
                    int index = i;
                    if (GUILayout.Button(p.Suggestions[i], button)) pending = () => controller.ChooseSuggestion(id, index);
                }
            }

            GUILayout.BeginHorizontal();
            if (p.Status == PromptStatus.Draft || p.Status == PromptStatus.Queued || p.Status == PromptStatus.Failed)
            {
                if (GUILayout.Button(p.Status == PromptStatus.Failed ? "Edit and retry" : "Edit", button)) { editingId = id; text = p.RawText; }
                if (p.Status != PromptStatus.Failed)
                {
                    if (GUILayout.Button("Up", button, GUILayout.Width(70f))) pending = () => controller.Move(id, -1);
                    if (GUILayout.Button("Down", button, GUILayout.Width(70f))) pending = () => controller.Move(id, 1);
                }
            }
            if (p.Status != PromptStatus.Done)
            {
                if (GUILayout.Button(p.Status == PromptStatus.Active ? "Stop" : p.Status == PromptStatus.Failed ? "Remove" : "Cancel", button, GUILayout.Width(110f)))
                    pending = () => controller.Cancel(id);
            }
            else if (GUILayout.Button("Remove", button, GUILayout.Width(110f))) pending = () => controller.Cancel(id);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        // Tiny feed of what the AI lanes are doing (jobs, not thoughts). Nobody has to read it; it shows the engine is alive.
        private void DrawAiStatus()
        {
            if (ai == null || !ai.IsReady) return;
            string line = string.Join("   ", ai.Scheduler.StatusLines(3).ToArray());
            if (line.Length > 0) GUILayout.Label(line, small);
        }

        private void DrawInput()
        {
            if (message.Length > 0) GUILayout.Label(message, small);
            GUILayout.BeginHorizontal();
            text = GUILayout.TextField(text, 400, field, GUILayout.ExpandWidth(true), GUILayout.Height(44f));
            if (GUILayout.Button(editingId != null ? "Save" : "Send", button, GUILayout.Width(110f), GUILayout.Height(44f)))
            {
                string typed = text, id = editingId;
                pending = () => Send(typed, id);
            }
            GUILayout.EndHorizontal();
        }

        private void Send(string typed, string id)
        {
            InputVerdict v;
            bool ok;
            if (id != null) { v = controller.Edit(id, typed, out ok); }
            else { PlayerPrompt created; v = controller.Submit(typed, out created); ok = created != null; }

            if (ok) { text = string.Empty; editingId = null; message = string.Empty; return; }
            message = Explain(v);
        }

        private static string Explain(InputVerdict v)
        {
            switch (v)
            {
                case InputVerdict.Empty: return string.Empty;
                case InputVerdict.TooLong: return "Too long. Please make it shorter.";
                case InputVerdict.Personal: return "Please don't type personal details or links.";
                case InputVerdict.Instruction: return "I can't use that text.";
                case InputVerdict.AdultTopic: return "Please write something else.";
                case InputVerdict.Crisis: return PlayerInputGate.CrisisReply("en");
                default: return "The list is full. Finish or remove one first.";
            }
        }

        private void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            button = new GUIStyle(GUI.skin.button) { fontSize = 16, wordWrap = true };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 18 };
        }
    }
}
