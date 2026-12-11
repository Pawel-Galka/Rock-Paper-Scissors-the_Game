using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class ConfirmDialog : MonoBehaviour
    {
        private const float FadeDuration = 0.15f;

        private static readonly Color PanelColor = new Color(0.055f, 0.055f, 0.067f, 0.96f);
        private static readonly Color BorderColor = new Color(0.153f, 0.153f, 0.165f, 1f);
        private static readonly Color AccentColor = new Color(0.918f, 0.345f, 0.047f, 1f);
        private static readonly Color TitleColor = new Color(0.98f, 0.98f, 0.98f, 1f);
        private static readonly Color SubtitleColor = new Color(0.63f, 0.63f, 0.63f, 1f);

        private CanvasGroup group;
        private RectTransform panel;
        private Action onConfirm;
        private Coroutine fade;

        public bool IsOpen { get; private set; }

        public static ConfirmDialog Attach(Button opener, string title, string question, string confirmLabel,
            string cancelLabel, Action onConfirm, TMP_FontAsset bodyFont = null)
        {
            if (opener == null) return null;
            Canvas canvas = opener.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;

            var root = new GameObject("ConfirmDialog " + title, typeof(RectTransform), typeof(CanvasGroup));
            var dialog = root.AddComponent<ConfirmDialog>();
            dialog.onConfirm = onConfirm;
            dialog.Build(canvas, opener, title, question, confirmLabel, cancelLabel, bodyFont);
            opener.onClick.AddListener(dialog.Open);
            return dialog;
        }

        private void Build(Canvas canvas, Button styleButton, string title, string question, string confirmLabel,
            string cancelLabel, TMP_FontAsset bodyFont)
        {
            var rect = (RectTransform)transform;
            rect.SetParent(canvas.transform, false);
            Stretch(rect);
            group = GetComponent<CanvasGroup>();

            Image dim = NewImage("Dim", rect, new Color(0f, 0f, 0f, 0.65f));
            Stretch(dim.rectTransform);
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dimButton.onClick.AddListener(Close);

            Image window = NewImage("Window", rect, PanelColor);
            panel = window.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(720f, 290f);

            bool casino = CopyCasinoLayer(canvas.transform, "Casino Shadow", new Color(0f, 0f, 0f, 0.6f), -26f, -8f) &&
                          CopyCasinoLayer(canvas.transform, "Casino Fill", new Color(0.045f, 0.036f, 0.042f, 0.97f), 0f, 0f) &&
                          CopyCasinoLayer(canvas.transform, "Casino Frame", new Color(0.87f, 0.68f, 0.34f, 0.6f), 0f, 0f);
            if (casino)
            {
                window.color = new Color(0f, 0f, 0f, 0f);
            }
            else
            {
                for (int i = panel.childCount - 1; i >= 0; i--) Destroy(panel.GetChild(i).gameObject);
                Edge("BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), BorderColor);
                Edge("BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), BorderColor);
                Edge("BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), BorderColor);
                Edge("BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), BorderColor);
                Edge("TopAccent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 4f), AccentColor);
            }

            TMP_Text styleLabel = styleButton.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset titleFont = styleLabel != null ? styleLabel.font : null;
            if (bodyFont == null) bodyFont = ChatBox.FindFont(canvas.transform, "Roboto");
            if (bodyFont == null) bodyFont = titleFont;

            TextMeshProUGUI titleText = NewText("Title", title, titleFont, 52f, TitleColor, 0f);
            Row(titleText.rectTransform, -64f, 64f);
            TextMeshProUGUI subtitle = NewText("Subtitle", question, bodyFont, 16f, SubtitleColor, 8f);
            Row(subtitle.rectTransform, -112f, 24f);
            Image divider = NewImage("Divider", panel, BorderColor);
            Row(divider.rectTransform, -149.5f, 1f);
            if (casino)
            {
                titleText.enableVertexGradient = true;
                var gold = new Color(0.93f, 0.72f, 0.4f, 1f);
                titleText.colorGradient = new VertexGradient(Color.white, Color.white, gold, gold);
                subtitle.color = new Color(0.9f, 0.85f, 0.76f, 1f);
                Image line = FindCasinoImage(canvas.transform, "Casino Line");
                if (line != null) divider.sprite = line.sprite;
                divider.color = new Color(0.87f, 0.68f, 0.34f, line != null ? 0.5f : 0.3f);
                Row(divider.rectTransform, -149.5f, line != null ? 2f : 1f);
            }

            panel.gameObject.SetActive(false);
            CopyButton(styleButton, "Btn_Confirm", confirmLabel, new Vector2(-140f, 64f), Confirm);
            CopyButton(styleButton, "Btn_Cancel", cancelLabel, new Vector2(140f, 64f), Close);
            panel.gameObject.SetActive(true);

            SetVisible(false, immediate: true);
        }

        private void Update()
        {
            if (!IsOpen) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        public void Open()
        {
            if (IsOpen) return;
            transform.SetAsLastSibling();
            SetVisible(true, immediate: false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            SetVisible(false, immediate: false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void Confirm()
        {
            if (!IsOpen) return;
            SetVisible(false, immediate: true);
            onConfirm?.Invoke();
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void CopyButton(Button style, string objectName, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            Button button = Instantiate(style, panel);
            button.name = objectName;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
            button.interactable = true;

            var layout = button.GetComponent<LayoutElement>();
            if (layout != null) layout.ignoreLayout = true;
            var buttonRect = (RectTransform)button.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = position;
            buttonRect.sizeDelta = new Vector2(260f, 56f);
            buttonRect.localScale = Vector3.one;
            buttonRect.localRotation = Quaternion.identity;

            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                text.text = label;
                text.alignment = TextAlignmentOptions.Center;
                RectTransform labelRect = text.rectTransform;
                if (labelRect.anchorMin.x != 0f || labelRect.anchorMax.x != 1f) continue;
                labelRect.offsetMin = new Vector2(0f, labelRect.offsetMin.y);
                labelRect.offsetMax = new Vector2(0f, labelRect.offsetMax.y);
            }
        }

        private bool CopyCasinoLayer(Transform canvas, string layerName, Color color, float inset, float drop)
        {
            Image style = FindCasinoImage(canvas, layerName);
            if (style == null) return false;
            Image image = NewImage(layerName, panel, color);
            image.sprite = style.sprite;
            image.type = style.type;
            image.pixelsPerUnitMultiplier = style.pixelsPerUnitMultiplier;
            image.raycastTarget = false;
            RectTransform layer = image.rectTransform;
            Stretch(layer);
            layer.offsetMin = new Vector2(inset, inset + drop);
            layer.offsetMax = new Vector2(-inset, -inset + drop);
            return true;
        }

        private Image FindCasinoImage(Transform canvas, string imageName)
        {
            foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                if (image.name == imageName && image.sprite != null && !image.transform.IsChildOf(transform)) return image;
            }

            return null;
        }

        private void Edge(string objectName, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            Image edge = NewImage(objectName, panel, color);
            RectTransform edgeRect = edge.rectTransform;
            edgeRect.anchorMin = anchorMin;
            edgeRect.anchorMax = anchorMax;
            edgeRect.pivot = new Vector2(anchorMax.x == anchorMin.x ? anchorMin.x : 0.5f, anchorMax.y == anchorMin.y ? anchorMin.y : 0.5f);
            edgeRect.anchoredPosition = Vector2.zero;
            edgeRect.sizeDelta = size;
        }

        private static void Row(RectTransform row, float y, float height)
        {
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = new Vector2(0f, y);
            row.sizeDelta = new Vector2(-112f, height);
        }

        private TextMeshProUGUI NewText(string objectName, string value, TMP_FontAsset font, float size, Color color, float spacing)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(panel, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.characterSpacing = spacing;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static Image NewImage(string objectName, Transform parent, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void SetVisible(bool visible, bool immediate)
        {
            IsOpen = visible;
            if (fade != null) StopCoroutine(fade);
            fade = null;

            group.interactable = visible;
            group.blocksRaycasts = visible;

            if (immediate || !isActiveAndEnabled && !visible)
            {
                group.alpha = visible ? 1f : 0f;
                panel.localScale = Vector3.one;
                gameObject.SetActive(visible);
                return;
            }

            gameObject.SetActive(true);
            fade = StartCoroutine(Fade(visible));
        }

        private IEnumerator Fade(bool visible)
        {
            float from = group.alpha;
            float to = visible ? 1f : 0f;
            float t = 0f;
            while (t < FadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / FadeDuration);
                group.alpha = Mathf.Lerp(from, to, k);
                panel.localScale = Vector3.one * Mathf.Lerp(visible ? 0.96f : 1f, visible ? 1f : 0.96f, k);
                yield return null;
            }

            group.alpha = to;
            panel.localScale = Vector3.one;
            fade = null;
            if (!visible) gameObject.SetActive(false);
        }
    }
}
