using System.Collections.Generic;
using System.Text;
using TheRPS.Gameplay;
using TMPro;
using UnityEngine;

namespace TheRPS.UI
{
    public class MainMenuRecordsPanel : MonoBehaviour
    {
        [Tooltip("Inactive styled panel cloned as the base (Panel_StyleTemplate). Found by name when empty.")]
        [SerializeField] private RectTransform styleTemplate;
        [SerializeField] private Vector2 size = new Vector2(440f, 820f);
        [Tooltip("Distance of the panel from the right edge of the screen.")]
        [SerializeField] private float rightMargin = 50f;
        [SerializeField] private int maxRankRows = 8;
        [SerializeField] private Color accent = new Color(0.918f, 0.345f, 0.047f, 1f);
        [SerializeField] private Color muted = new Color(0.63f, 0.63f, 0.63f, 1f);
        [SerializeField] private Color gold = new Color(1f, 0.78f, 0.25f, 1f);

        private const string AccentHex = "#EA580C";
        private const string GreyHex = "#A1A1A1";

        private TextMeshProUGUI rankNames;
        private TextMeshProUGUI rankWins;
        private TextMeshProUGUI statLabels;
        private TextMeshProUGUI statValues;
        private CanvasGroup group;
        private readonly List<GameObject> otherPanels = new List<GameObject>();

        private void Update()
        {
            if (group == null) return;

            bool covered = false;
            foreach (GameObject other in otherPanels)
            {
                if (other != null && other.activeInHierarchy)
                {
                    covered = true;
                    break;
                }
            }

            group.alpha = Mathf.MoveTowards(group.alpha, covered ? 0f : 1f, Time.unscaledDeltaTime * 6f);
        }

        private void Start()
        {
            if (!Build()) return;
            Refresh();
            MatchRecords.Changed += Refresh;
        }

        private void OnDestroy()
        {
            MatchRecords.Changed -= Refresh;
        }

        private bool Build()
        {
            if (styleTemplate == null || styleTemplate.CompareTag("EditorOnly"))
            {
                styleTemplate = transform.Find("Panel_HostSession") as RectTransform;
            }

            if (styleTemplate == null)
            {
                Debug.LogWarning("[MainMenuRecordsPanel] Panel_HostSession not found: no ranking panel.", this);
                return false;
            }

            RectTransform panel = Instantiate(styleTemplate, styleTemplate.parent);
            panel.name = "Panel_Records";

            panel.SetSiblingIndex(styleTemplate.GetSiblingIndex());
            group = panel.GetComponent<CanvasGroup>();
            if (group == null) group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 1f;
            foreach (Transform sibling in panel.parent)
            {
                if (sibling != panel && sibling.name.StartsWith("Panel_")) otherPanels.Add(sibling.gameObject);
            }
            panel.gameObject.SetActive(true);
            panel.anchorMin = panel.anchorMax = new Vector2(1f, 0.5f);
            panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-rightMargin, 0f);
            panel.sizeDelta = size;
            panel.localScale = Vector3.one;

            TextMeshProUGUI subtitle = null;
            var remove = new List<GameObject>();
            foreach (Transform child in panel)
            {
                switch (child.name)
                {
                    case "Title":
                        SetText(child, "RANKING");
                        break;
                    case "Subtitle":
                        SetText(child, "TOP PLAYERS");
                        subtitle = child.GetComponent<TextMeshProUGUI>();
                        break;
                    case "BorderTop":
                    case "BorderBottom":
                    case "BorderLeft":
                    case "BorderRight":
                    case "TopAccent":
                    case "Divider":
                        break;
                    default:

                        if (!child.name.StartsWith("Casino ")) remove.Add(child.gameObject);
                        break;
                }
            }
            foreach (GameObject go in remove) Destroy(go);

            if (subtitle == null)
            {
                Debug.LogWarning("[MainMenuRecordsPanel] The panel template has no Subtitle text.", this);
                return false;
            }

            const float inset = 56f;
            rankNames = Body(panel, subtitle, "RankNames", -176f, 330f, TextAlignmentOptions.TopLeft, inset);
            rankWins = Body(panel, subtitle, "RankWins", -176f, 330f, TextAlignmentOptions.TopRight, inset);
            rankNames.fontSize = rankWins.fontSize = subtitle.fontSize * 1.35f;

            TextMeshProUGUI header = Body(panel, subtitle, "StatsHeader", -526f, 30f, TextAlignmentOptions.TopLeft, inset);
            header.text = "YOUR STATS";
            header.color = accent;
            header.fontSize = subtitle.fontSize * 1.15f;

            statLabels = Body(panel, subtitle, "StatLabels", -566f, 240f, TextAlignmentOptions.TopLeft, inset);
            statValues = Body(panel, subtitle, "StatValues", -566f, 240f, TextAlignmentOptions.TopRight, inset);
            statLabels.color = muted;
            return true;
        }

        private static void SetText(Transform target, string value)
        {
            if (target.TryGetComponent(out TextMeshProUGUI text)) text.text = value;
        }

        private static TextMeshProUGUI Body(RectTransform panel, TextMeshProUGUI style, string name, float top, float height,
            TextAlignmentOptions alignment, float inset)
        {
            TextMeshProUGUI text = Instantiate(style, panel);
            text.name = name;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(inset, top - height);
            rect.offsetMax = new Vector2(-inset, top);
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.lineSpacing = 22f;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private void Refresh()
        {
            if (rankNames == null) return;

            List<MatchRecords.RankEntry> ranking = MatchRecords.SortedRanking();
            var names = new StringBuilder();
            var wins = new StringBuilder();
            if (ranking.Count == 0)
            {
                names.Append($"<color={GreyHex}>NO WINS YET.\nPLAY A MATCH ONLINE!</color>");
            }

            int place = 0;
            int previousWins = -1;
            for (int i = 0; i < ranking.Count && i < maxRankRows; i++)
            {
                MatchRecords.RankEntry entry = ranking[i];
                if (entry.Wins != previousWins) place = i + 1;
                previousWins = entry.Wins;

                string placeColor = place == 1 ? ColorUtility.ToHtmlStringRGB(gold) : AccentHex.TrimStart('#');
                names.Append($"<color=#{placeColor}>{place}.</color>  {entry.Name}\n");
                wins.Append(entry.Wins == 1 ? "1 WIN\n" : $"{entry.Wins} WINS\n");
            }

            if (ranking.Count > maxRankRows)
            {
                names.Append($"<color={GreyHex}>+{ranking.Count - maxRankRows} MORE</color>");
            }

            rankNames.text = names.ToString();
            rankWins.text = wins.ToString();

            MatchRecords.Data data = MatchRecords.Current;
            int winRate = data.Played > 0 ? Mathf.RoundToInt(100f * data.Wins / data.Played) : 0;
            statLabels.text =
                "MATCHES PLAYED\nWINS / LOSSES / DRAWS\nWIN RATE\nBEST WIN STREAK\nCLASHES WON\nDAMAGE DEALT\nBIGGEST HIT\nCARDS BURNED";
            statValues.text =
                $"{data.Played}\n{data.Wins} / {data.Losses} / {data.Draws}\n{winRate}%\n{data.BestStreak}\n" +
                $"{data.ClashesWon}\n{data.DamageDealt}\n{data.BiggestHit}\n{data.Burns}";
        }
    }
}
