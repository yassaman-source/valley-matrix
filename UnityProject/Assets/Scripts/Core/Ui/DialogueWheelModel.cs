using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Valley.AI;

namespace Valley.Ui
{
    public enum WheelState
    {
        Idle,          // closed
        Preparing,     // no scene yet: Matrix is writing it (the view shows "...")
        Unavailable,   // no scene and background AI is paused (light model): the view offers "walk away", nothing is invented
        Ready,         // cards are shown, the player picks one
        Waiting,       // picked, waiting for the villager's reply
        Replied,       // the villager answered; ReplyText is set
        Silent         // the villager gave no usable line (nod); never a canned line
    }

    /// <summary>Look of one tone card. Keys are stable names, the Unity view maps icons to sprites.</summary>
    public struct ToneStyle
    {
        public string ColorHex;
        public string Icon;
    }

    public static class ToneStyles
    {
        public static ToneStyle For(DialogueTone t)
        {
            switch (t)
            {
                case DialogueTone.Kind: return new ToneStyle { ColorHex = "#7FB77E", Icon = "heart" };
                case DialogueTone.Loyal: return new ToneStyle { ColorHex = "#5B8DEF", Icon = "shield" };
                case DialogueTone.Neutral: return new ToneStyle { ColorHex = "#9AA0A6", Icon = "dot" };
                case DialogueTone.Curious: return new ToneStyle { ColorHex = "#E8C547", Icon = "question" };
                case DialogueTone.Firm: return new ToneStyle { ColorHex = "#E8903A", Icon = "exclaim" };
                default: return new ToneStyle { ColorHex = "#B5524F", Icon = "flame" };
            }
        }
    }

    public sealed class WheelCard
    {
        public DialogueTone Tone;
        public string Label;       // "KIND" ... (English key; the view may translate)
        public string Text;        // what the player says
        public bool HasReply;      // reply already written: picking is instant
        public bool Hard;          // Firm / Harsh
        public ToneStyle Style;
    }

    /// <summary>
    /// View model of the mobile dialogue wheel (docs/DIALOGUE_WHEEL_MOBILE.md): big cards in the lower half, one per allowed tone,
    /// bound to the existing SceneWriter / DialogueRunner / SceneBook. It holds no rules of its own: the tones come from
    /// DialogueTones.Available + DialogueRules, the effects from DialogueRunner. Pure C#, no Unity types.
    /// Call Open, then Refresh every second or so while Preparing, then Pick when the player taps a card.
    /// </summary>
    public sealed class DialogueWheelModel
    {
        /// <summary>Minimum card height in points: a thumb target (the view must not go below it).</summary>
        public const int MinCardHeight = 64;

        private readonly SceneWriter scenes;
        private readonly DialogueRunner runner;
        private readonly NpcMemoryBook book;
        private readonly Func<string, PersonaCard> cardOf;
        private readonly List<WheelCard> cards = new List<WheelCard>();
        private int day, minute;

        public DialogueWheelModel(SceneWriter scenes, DialogueRunner runner, NpcMemoryBook book, Func<string, PersonaCard> cardOf)
        {
            if (scenes == null) throw new ArgumentNullException(nameof(scenes));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            if (book == null) throw new ArgumentNullException(nameof(book));
            if (cardOf == null) throw new ArgumentNullException(nameof(cardOf));
            this.scenes = scenes; this.runner = runner; this.book = book; this.cardOf = cardOf;
        }

        /// <summary>Set from ActiveModelSelector.AllowsBackground. false = no new scene can be written right now.</summary>
        public Func<bool> BackgroundAllowed { get; set; }

        public WheelState State { get; private set; }
        public string NpcId { get; private set; }
        public string NpcName { get; private set; }
        public string Opener { get; private set; }
        public string ReplyText { get; private set; }
        public DialogueTone? Picked { get; private set; }
        public IReadOnlyList<WheelCard> Cards { get { return cards; } }

        public bool IsOpen { get { return State != WheelState.Idle; } }

        public void Open(string npcId, int dayNow, int minuteNow)
        {
            Close();
            PersonaCard card = cardOf(npcId);
            if (card == null) return;
            NpcId = npcId; NpcName = card.name; day = dayNow; minute = minuteNow;
            State = WheelState.Preparing;
            if (!scenes.IsFresh(npcId)) scenes.Request(npcId);    // a stale scene is still shown; a better one replaces it later
            Refresh();
        }

        public void Close()
        {
            State = WheelState.Idle;
            NpcId = null; NpcName = null; Opener = null; ReplyText = null; Picked = null;
            cards.Clear();
        }

        /// <summary>Rebuilds the cards from the SceneBook. Safe to call often. Does nothing once the player picked.</summary>
        public void Refresh()
        {
            if (State != WheelState.Preparing && State != WheelState.Unavailable && State != WheelState.Ready) return;
            PersonaCard card = cardOf(NpcId);
            DialogueScene scene = scenes.Get(NpcId);
            if (card == null || scene == null || string.IsNullOrEmpty(scene.Opener) || scene.Options.Count == 0)
            {
                cards.Clear(); Opener = null;
                bool allowed = BackgroundAllowed == null || BackgroundAllowed();
                State = allowed ? WheelState.Preparing : WheelState.Unavailable;
                return;
            }

            bool hard = DialogueRules.AllowsHardTones(card, scenes.Mature, scenes.Strict);
            List<DialogueTone> allowedTones = DialogueTones.Available(book.Get(NpcId).Loyalty, hard);
            cards.Clear();
            for (int i = 0; i < allowedTones.Count; i++)
            {
                DialogueOption o = scene.Find(allowedTones[i]);
                if (o == null || string.IsNullOrEmpty(o.Text)) continue;
                cards.Add(new WheelCard
                {
                    Tone = o.Tone, Label = DialogueTones.Label(o.Tone), Text = o.Text,
                    HasReply = !string.IsNullOrEmpty(o.Reply), Hard = DialogueTones.IsHard(o.Tone), Style = ToneStyles.For(o.Tone)
                });
            }
            Opener = scene.Opener;
            State = cards.Count == 0 ? WheelState.Preparing : WheelState.Ready;
        }

        /// <summary>The player taps a card. Only works in Ready, only for a tone that is on screen.</summary>
        public async Task<NpcReply> PickAsync(DialogueTone tone)
        {
            if (State != WheelState.Ready) return new NpcReply { Reason = "not ready" };
            bool shown = false;
            for (int i = 0; i < cards.Count; i++) if (cards[i].Tone == tone) shown = true;
            if (!shown) return new NpcReply { Reason = "not offered" };

            Picked = tone;
            State = WheelState.Waiting;
            NpcReply r = await runner.PickAsync(NpcId, tone, day, minute);
            if (State != WheelState.Waiting) return r;       // closed while waiting
            if (r.HasText) { ReplyText = r.Text; State = WheelState.Replied; }
            else State = WheelState.Silent;
            return r;
        }
    }
}
