using System.Collections.Generic;
using UnityEngine;
using Valley.AI;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Loads persona cards from Resources/Personas/*.json (copy ai_schemas/personas/*.json there; the build/sync
    /// step is not automated yet). Invalid cards are skipped and logged, never fatal: the game must still run.
    /// </summary>
    public sealed class PersonaLibrary
    {
        private readonly Dictionary<string, PersonaCard> cards = new Dictionary<string, PersonaCard>();

        public int Count { get { return cards.Count; } }

        public static PersonaLibrary LoadFromResources(string folder = "Personas")
        {
            var lib = new PersonaLibrary();
            TextAsset[] assets = Resources.LoadAll<TextAsset>(folder);
            for (int i = 0; i < assets.Length; i++)
            {
                PersonaCard card;
                try { card = JsonUtility.FromJson<PersonaCard>(assets[i].text); }
                catch (System.Exception e) { Debug.LogWarning("Persona parse failed " + assets[i].name + ": " + e.Message); continue; }
                List<string> errors = PersonaValidator.Validate(card);
                if (errors.Count > 0) { Debug.LogWarning("Persona " + assets[i].name + " invalid: " + string.Join(", ", errors.ToArray())); continue; }
                lib.cards[card.id] = card;
            }
            return lib;
        }

        public PersonaCard Get(string id)
        {
            PersonaCard c;
            return cards.TryGetValue(id, out c) ? c : null;
        }

        public IEnumerable<PersonaCard> All { get { return cards.Values; } }
    }
}
