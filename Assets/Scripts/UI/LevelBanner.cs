using TheRPS.Gameplay;
using TheRPS.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class LevelBanner : MonoBehaviour
    {
        private const float FadeIn = 0.25f;
        private const float Hold = 2.1f;
        private const float FadeOut = 0.45f;

        private LevelAmbience ambience;
        private CanvasGroup group;
        private RectTransform band;
        private Image lineTop;
        private Image lineBottom;
        private TextMeshProUGUI levelLabel;
        private TextMeshProUGUI nameLabel;
        private TextMeshProUGUI rulesLabel;
        private TextMeshProUGUI hudLevelText;
        private Sprite fadeLine;
        private Sprite diamond;
        private readonly System.Collections.Generic.List<Image> diamonds = new System.Collections.Generic.List<Image>();

        private GamePhase lastPhase = GamePhase.WaitingForPlayers;
        private int lastLevel = -1;
        private float shownAt = -100f;

        public static void Attach(LevelAmbience ambience)
        {
            Canvas canvas = LevelAmbience.FindGameCanvas();
            if (canvas == null) return;

            var go = new GameObject("Level Banner", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var banner = go.AddComponent<LevelBanner>();
            banner.ambience = ambience;
            banner.Build(canvas.transform);
        }

        private void Build(Transform canvas)
        {
            TMP_FontAsset titleFont = FindFont(canvas, "RoundText");
            TMP_FontAsset bodyFont = FindFont(canvas, "PhaseText");
            hudLevelText = FindText(canvas, "LevelText");

            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            fadeLine = FindSprite(canvas, "Casino Line");
            diamond = FindSprite(canvas, "Casino Diamond");

            band = NewRect("Band", transform);
            band.anchorMin = new Vector2(0f, 0.5f);
            band.anchorMax = new Vector2(1f, 0.5f);
            band.sizeDelta = new Vector2(0f, 250f);
            band.anchoredPosition = new Vector2(0f, 90f);
            Image background = band.gameObject.AddComponent<Image>();
            background.sprite = fadeLine;
            background.color = new Color(0.02f, 0.015f, 0.02f, fadeLine != null ? 0.9f : 0.78f);
            background.raycastTarget = false;

            lineTop = Line(band, "LineTop", 1f);
            lineBottom = Line(band, "LineBottom", 0f);

            levelLabel = Label(band, "Level", bodyFont, 22f, 64f, new Color(1f, 0.86f, 0.52f));
            levelLabel.characterSpacing = 14f;
            nameLabel = Label(band, "Name", titleFont, 104f, 0f, Color.white);
            nameLabel.enableVertexGradient = true;
            nameLabel.colorGradient = new VertexGradient(Color.white, Color.white, new Color(0.78f, 0.78f, 0.78f), new Color(0.78f, 0.78f, 0.78f));
            rulesLabel = Label(band, "Rules", bodyFont, 19f, -78f, new Color(0.9f, 0.85f, 0.76f));
            rulesLabel.characterSpacing = 6f;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || !game.IsSpawned) return;

            int level = LevelAmbience.LevelOf(game);
            GamePhase phase = game.Phase;
            LevelAmbience.Mood mood = ambience != null ? ambience.MoodOf(level) : null;
            Color color = mood != null ? mood.uiColor : Color.white;

            bool matchStarted = phase == GamePhase.Mulligan && lastPhase != GamePhase.Mulligan;
            if (matchStarted || (level != lastLevel && lastLevel >= 0 && phase != GamePhase.GameOver)) Show(level, color);
            lastPhase = phase;
            lastLevel = level;

            if (hudLevelText != null) hudLevelText.color = color;
            Animate();
        }

        private void Show(int level, Color color)
        {
            LevelDefinition definition = LevelDatabase.Get(level);
            levelLabel.text = $"LEVEL {LevelDatabase.Wrap(level) + 1}";
            nameLabel.text = definition.Name;
            nameLabel.color = color;
            rulesLabel.text = definition.Tagline;
            lineTop.color = lineBottom.color = color;
            foreach (Image gem in diamonds) gem.color = color;
            shownAt = Time.time;
        }

        private void Animate()
        {
            float t = Time.time - shownAt;
            float total = FadeIn + Hold + FadeOut;
            if (t > total)
            {
                group.alpha = 0f;
                return;
            }

            float alpha = t < FadeIn ? t / FadeIn : t > FadeIn + Hold ? 1f - (t - FadeIn - Hold) / FadeOut : 1f;
            group.alpha = Mathf.Clamp01(alpha);

            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / FadeIn), 3f);
            band.localScale = new Vector3(1f, Mathf.Lerp(0.05f, 1f, open), 1f);
            float punch = Mathf.Clamp01(t / 0.35f);
            nameLabel.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, 1f - Mathf.Pow(1f - punch, 3f));
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private Image Line(RectTransform parent, string name, float y)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = new Vector2(0.1f, y);
            rect.anchorMax = new Vector2(0.9f, y);
            rect.sizeDelta = new Vector2(0f, fadeLine != null ? 2f : 3f);
            rect.anchoredPosition = Vector2.zero;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = fadeLine;
            image.raycastTarget = false;
            if (fadeLine == null) rect.anchorMin = new Vector2(0f, y);
            if (fadeLine == null) rect.anchorMax = new Vector2(1f, y);

            if (diamond != null)
            {
                RectTransform gem = NewRect(name + "Diamond", rect);
                gem.anchorMin = gem.anchorMax = new Vector2(0.5f, 0.5f);
                gem.sizeDelta = new Vector2(18f, 18f);
                Image gemImage = gem.gameObject.AddComponent<Image>();
                gemImage.sprite = diamond;
                gemImage.raycastTarget = false;
                diamonds.Add(gemImage);
            }

            return image;
        }

        private static Sprite FindSprite(Transform root, string name)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name == name && image.sprite != null) return image.sprite;
            }

            return null;
        }

        private static TextMeshProUGUI Label(RectTransform parent, string name, TMP_FontAsset font, float size, float y, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(0f, size * 1.3f);
            rect.anchoredPosition = new Vector2(0f, y);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_FontAsset FindFont(Transform root, string name)
        {
            TextMeshProUGUI text = FindText(root, name);
            return text != null ? text.font : null;
        }

        private static TextMeshProUGUI FindText(Transform root, string name)
        {
            foreach (TextMeshProUGUI text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text.name == name) return text;
            }

            return null;
        }
    }
}
