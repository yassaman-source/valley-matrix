using TMPro;
using UnityEngine;
using Valley.Prompt;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Shows PlayerPrompt.LastResult for a few seconds when a prompt finishes (Done or Failed).
    /// Put it next to PromptController. Built in code, TMP + TextLabel. UNVERIFIED: never run in Unity.
    /// </summary>
    public sealed class ResultToast : MonoBehaviour
    {
        [SerializeField] private PromptController controller;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private float seconds = 5f;

        private RectTransform box;
        private TextLabel label;
        private float left;

        private void Awake() { if (controller == null) controller = GetComponent<PromptController>(); }
        private void OnEnable() { if (controller != null) controller.Finished += OnFinished; }
        private void OnDisable() { if (controller != null) controller.Finished -= OnFinished; }

        private void OnFinished(PlayerPrompt p)
        {
            if (string.IsNullOrEmpty(p.LastResult)) return;
            if (box == null)
            {
                Canvas c = UiFactory.CreateCanvas("ResultToast", 60);
                box = UiFactory.Panel(c.transform, "Box", new Color(0.1f, 0.1f, 0.12f, 0.92f));
                box.anchorMin = new Vector2(0.05f, 0.88f); box.anchorMax = new Vector2(0.95f, 0.97f); box.offsetMin = box.offsetMax = Vector2.zero;
                label = UiFactory.Label(box, "Text", 40f, Color.white, font);
                UiFactory.Stretch(label.GetComponent<RectTransform>(), 20f, 10f, 20f, 10f);
            }
            label.Set(p.LastResult);
            box.gameObject.SetActive(true);
            left = seconds;
        }

        private void Update()
        {
            if (box == null || !box.gameObject.activeSelf) return;
            left -= Time.unscaledDeltaTime;
            if (left <= 0f) box.gameObject.SetActive(false);
        }
    }
}
