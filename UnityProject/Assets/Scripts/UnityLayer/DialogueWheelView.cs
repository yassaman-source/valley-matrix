using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Valley.AI;
using Valley.Ui;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Mobile dialogue wheel (docs/DIALOGUE_WHEEL_MOBILE.md): the villager's opener on top, big tone cards in the LOWER half of the screen
    /// (each at least DialogueWheelModel.MinCardHeight points tall), the reply after a tap. All rules live in DialogueWheelModel.
    /// Call Show(npcId) from the game; it needs AiController (scenes are written by the Matrix lane). Built in code, no prefabs.
    /// UNVERIFIED: never run in Unity. Cards are drawn in the screen's lower half; text goes through TextLabel.
    /// </summary>
    public sealed class DialogueWheelView : MonoBehaviour
    {
        [SerializeField] private GameBootstrap game;
        [SerializeField] private AiController ai;
        [SerializeField] private TMP_FontAsset font;      // must contain Latin + Arabic presentation forms
        [SerializeField] private float cardHeight = 150f; // reference pixels at 1080x1920 (>= 64 points on a phone)

        private PersonaLibrary personas;
        private DialogueWheelModel model;
        private SceneWriter scenes;
        private Canvas canvas;
        private RectTransform root, cardsArea;
        private TextLabel title, opener, reply;
        private WheelState shown = WheelState.Idle;
        private float sinceRefresh;
        private readonly List<GameObject> cardObjects = new List<GameObject>();

        public DialogueWheelModel Model { get { return model; } }

        private void Awake()
        {
            if (game == null) game = GetComponent<GameBootstrap>();
            if (ai == null) ai = GetComponent<AiController>();
        }

        private bool EnsureModel()
        {
            if (model != null) return true;
            if (ai == null || !ai.IsReady || game == null || game.State == null) return false;
            if (personas == null) personas = PersonaLibrary.LoadFromResources();
            System.Func<string, PersonaCard> cardOf = id => personas.Get(id);
            scenes = new SceneWriter(game.State.Log, game.State.Memories, ai.Scheduler, game.Ai, cardOf, game.State.Scenes);
            scenes.CalendarLine = ai.Conversation.CalendarLine;
            var runner = new DialogueRunner(scenes, ai.Conversation, game.State.Memories, game.State.Log, cardOf);
            model = new DialogueWheelModel(scenes, runner, game.State.Memories, cardOf);
            model.BackgroundAllowed = () => ai.Models.AllowsBackground;
            return true;
        }

        public void Show(string npcId)
        {
            if (!EnsureModel()) { Debug.LogWarning("DialogueWheelView: AI is not ready."); return; }
            BuildRoot();
            var c = game.State.Clock;
            model.Open(npcId, c.Day, c.MinuteOfDay);
            root.gameObject.SetActive(true);
            shown = WheelState.Idle;
            Redraw();
        }

        public void Hide()
        {
            if (model != null) model.Close();
            if (root != null) root.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (model == null || !model.IsOpen) return;
            sinceRefresh += Time.unscaledDeltaTime;
            if (sinceRefresh >= 0.5f) { sinceRefresh = 0f; model.Refresh(); }
            if (model.State != shown) Redraw();
        }

        private void BuildRoot()
        {
            if (root != null) return;
            canvas = UiFactory.CreateCanvas("DialogueWheel", 50);
            root = UiFactory.Panel(canvas.transform, "Root", new Color(0f, 0f, 0f, 0.35f));
            UiFactory.Stretch(root, 0, 0, 0, 0);

            // upper half: who is talking and what they said
            RectTransform top = UiFactory.Panel(root, "Top", new Color(0.08f, 0.08f, 0.1f, 0.85f));
            top.anchorMin = new Vector2(0.04f, 0.56f); top.anchorMax = new Vector2(0.96f, 0.94f);
            top.offsetMin = top.offsetMax = Vector2.zero;
            title = UiFactory.Label(top, "Title", 44f, Color.white, font);
            Place(title.GetComponent<RectTransform>(), 0.04f, 0.78f, 0.96f, 0.98f);
            opener = UiFactory.Label(top, "Opener", 48f, new Color(1f, 0.95f, 0.8f), font);
            Place(opener.GetComponent<RectTransform>(), 0.04f, 0.04f, 0.96f, 0.76f);

            // lower half: the cards
            cardsArea = UiFactory.Panel(root, "Cards", new Color(0f, 0f, 0f, 0f));
            cardsArea.anchorMin = new Vector2(0.04f, 0.04f); cardsArea.anchorMax = new Vector2(0.96f, 0.52f);
            cardsArea.offsetMin = cardsArea.offsetMax = Vector2.zero;
            var layout = cardsArea.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f; layout.childControlHeight = false; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true; layout.childAlignment = TextAnchor.LowerCenter;

            reply = UiFactory.Label(root, "Reply", 48f, Color.white, font);
            Place(reply.GetComponent<RectTransform>(), 0.08f, 0.30f, 0.92f, 0.50f);
        }

        private static void Place(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0, y0); r.anchorMax = new Vector2(x1, y1); r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private void Redraw()
        {
            shown = model.State;
            for (int i = 0; i < cardObjects.Count; i++) Destroy(cardObjects[i]);
            cardObjects.Clear();
            title.Set(model.NpcName ?? string.Empty);
            reply.Set(string.Empty);

            switch (model.State)
            {
                case WheelState.Preparing: opener.Set("..."); break;
                case WheelState.Unavailable: opener.Set("..."); AddButton("OK", "#9AA0A6", Hide); break;
                case WheelState.Ready:
                    opener.Set(model.Opener);
                    foreach (WheelCard c in model.Cards)
                    {
                        WheelCard card = c;
                        AddButton(card.Text, card.Style.ColorHex, () => Pick(card.Tone));
                    }
                    break;
                case WheelState.Waiting: opener.Set(model.Opener); reply.Set("..."); break;
                case WheelState.Replied: reply.Set(model.ReplyText); AddButton("OK", "#9AA0A6", Hide); break;
                case WheelState.Silent: reply.Set("..."); AddButton("OK", "#9AA0A6", Hide); break;   // a nod, never a canned line
            }
        }

        private async void Pick(DialogueTone tone)
        {
            await model.PickAsync(tone);       // never throws; the next Update redraws
        }

        private void AddButton(string text, string colorHex, UnityEngine.Events.UnityAction onClick)
        {
            Color col = UiFactory.Hex(colorHex);
            RectTransform r = UiFactory.Panel(cardsArea, "Card", new Color(col.r, col.g, col.b, 0.92f));
            r.sizeDelta = new Vector2(0f, Mathf.Max(cardHeight, DialogueWheelModel.MinCardHeight * 2f));
            var btn = r.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            TextLabel l = UiFactory.Label(r, "Text", 44f, Color.black, font);
            UiFactory.Stretch(l.GetComponent<RectTransform>(), 24f, 12f, 24f, 12f);
            l.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Center;
            l.Set(text);
            cardObjects.Add(r.gameObject);
        }
    }
}
