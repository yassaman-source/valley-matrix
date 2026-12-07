using TMPro;
using UnityEngine;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Thin TextMeshPro label wrapper: Set(text) shows the text left-aligned with word wrapping. Never read the text back as game data.
    /// UNVERIFIED: never run in Unity.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TextLabel : MonoBehaviour
    {
        private TextMeshProUGUI tmp;
        private string logical = string.Empty;

        private TextMeshProUGUI Tmp { get { if (tmp == null) tmp = GetComponent<TextMeshProUGUI>(); return tmp; } }

        public string Logical { get { return logical; } }

        public void Set(string text)
        {
            logical = text ?? string.Empty;
            TextMeshProUGUI t = Tmp;
            t.enableWordWrapping = true;
            t.isRightToLeftText = false;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.text = logical;
        }
    }
}
