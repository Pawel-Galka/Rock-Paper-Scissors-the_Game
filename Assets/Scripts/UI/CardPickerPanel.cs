using System;
using System.Collections.Generic;
using TheRPS.Audio;
using TheRPS.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class CardPickerPanel : MonoBehaviour
    {
        [SerializeField] private CardArtLibrary library;
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI timerText;
        [Tooltip("Row of cards on offer (shop only).")]
        [SerializeField] private RectTransform offerRow;
        [SerializeField] private TextMeshProUGUI offerLabel;
        [Tooltip("Grid of the player's own cards (shop) or of the cards to pick from (single pick).")]
        [SerializeField] private RectTransform cardGrid;
        [SerializeField] private TextMeshProUGUI gridLabel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TextMeshProUGUI confirmLabel;

        [Header("Layout")]
        [SerializeField] private float gridScaleFew = 0.85f;
        [SerializeField] private float gridScaleMany = 0.55f;
        [SerializeField] private int fewCards = 6;

        private enum Mode { Closed, Shop, Pick }

        private readonly List<CardView> offerViews = new List<CardView>();
        private readonly List<CardView> gridViews = new List<CardView>();
        private readonly List<int> offerSelection = new List<int>();
        private readonly List<int> gridSelection = new List<int>();

        private Mode mode = Mode.Closed;
        private int maxSwaps;
        private Predicate<CardType> pickable;
        private Action<int[], int[]> onShopConfirm;
        private Action<int> onPickConfirm;
        private Vector2 gridHome;
        private Vector2 gridLabelHome;

        public int OpenedKey { get; private set; } = -1;
        public bool IsOpen => mode != Mode.Closed;

        private void Awake()
        {
            confirmButton.onClick.AddListener(OnConfirm);
            gridHome = cardGrid.anchoredPosition;
            gridLabelHome = gridLabel.rectTransform.anchoredPosition;
            SetVisible(false);
        }

        public void OpenShop(int key, IReadOnlyList<CardType> offer, IReadOnlyList<CardType> deck, int swaps, Action<int[], int[]> onConfirm)
        {
            mode = Mode.Shop;
            OpenedKey = key;
            maxSwaps = swaps;
            onShopConfirm = onConfirm;
            onPickConfirm = null;
            pickable = null;

            titleText.text = "THE SHOP";
            subtitleText.text = $"SWAP UP TO {swaps} OF YOUR CARDS FOR CARDS ON OFFER  ·  A CARD GIVEN FROM YOUR HAND IS REPLACED BY A RANDOM DRAW";
            offerLabel.text = "ON OFFER  ·  PICK WHAT YOU WANT";
            gridLabel.text = "YOUR CARDS  ·  PICK WHAT YOU GIVE AWAY";

            offerRow.gameObject.SetActive(true);
            offerLabel.gameObject.SetActive(true);
            Fill(offerViews, offerRow, offer);
            Fill(gridViews, cardGrid, deck);
            cardGrid.localScale = Vector3.one * gridScaleMany;
            cardGrid.anchoredPosition = gridHome;
            gridLabel.rectTransform.anchoredPosition = gridLabelHome;

            Open();
        }

        public void OpenPick(int key, string title, string subtitle, string gridCaption, IReadOnlyList<CardType> options,
            Predicate<CardType> canPick, Action<int> onConfirm)
        {
            mode = Mode.Pick;
            OpenedKey = key;
            onPickConfirm = onConfirm;
            onShopConfirm = null;
            pickable = canPick;

            titleText.text = title;
            subtitleText.text = subtitle;
            gridLabel.text = gridCaption;

            offerRow.gameObject.SetActive(false);
            offerLabel.gameObject.SetActive(false);
            Fill(gridViews, cardGrid, options);
            float scale = options.Count <= fewCards ? gridScaleFew : gridScaleMany;
            cardGrid.localScale = Vector3.one * scale;

            float height = scale;
            var layout = cardGrid.GetComponent<GridLayoutGroup>();
            if (layout != null)
            {
                int columns = Mathf.Max(1, layout.constraintCount);
                int rows = Mathf.Max(1, Mathf.CeilToInt(options.Count / (float)columns));
                height = (rows * layout.cellSize.y + (rows - 1) * layout.spacing.y) * scale;
            }
            cardGrid.anchoredPosition = new Vector2(gridHome.x, height * 0.5f);
            gridLabel.rectTransform.anchoredPosition = new Vector2(gridLabelHome.x, height * 0.5f + 34f);

            Open();
        }

        public void Close()
        {
            mode = Mode.Closed;
            OpenedKey = -1;
            SetVisible(false);
        }

        public void SetTimeLeft(float seconds)
        {
            timerText.text = seconds > 0f ? Mathf.CeilToInt(seconds).ToString() : "";
        }

        private void Open()
        {
            offerSelection.Clear();
            gridSelection.Clear();
            SetVisible(true);
            Refresh();
        }

        private void Fill(List<CardView> views, RectTransform parent, IReadOnlyList<CardType> cards)
        {
            while (views.Count < cards.Count)
            {
                CardView view = Instantiate(cardPrefab, parent);
                view.Clicked += OnCardClicked;
                views.Add(view);
            }

            for (int i = 0; i < views.Count; i++)
            {
                bool used = i < cards.Count;
                views[i].gameObject.SetActive(used);
                if (!used) continue;
                views[i].Index = i;
                views[i].ResetVisualState();
                views[i].Show(cards[i], library);
            }
        }

        private void OnCardClicked(CardView view)
        {
            bool inOffer = offerViews.Contains(view);

            if (mode == Mode.Shop)
            {
                List<int> selection = inOffer ? offerSelection : gridSelection;
                if (selection.Remove(view.Index)) GameAudio.PlaySelectCard();
                else if (selection.Count < maxSwaps)
                {
                    selection.Add(view.Index);
                    GameAudio.PlaySelectCard();
                }
            }
            else if (mode == Mode.Pick && !inOffer)
            {
                bool again = gridSelection.Contains(view.Index);
                gridSelection.Clear();
                if (!again) gridSelection.Add(view.Index);
                GameAudio.PlaySelectCard();
            }

            Refresh();
        }

        private void Refresh()
        {
            foreach (CardView view in offerViews)
            {
                if (!view.gameObject.activeSelf) continue;
                view.Interactable = mode == Mode.Shop;
                view.SetSelected(offerSelection.Contains(view.Index));
            }

            foreach (CardView view in gridViews)
            {
                if (!view.gameObject.activeSelf) continue;
                bool chosen = gridSelection.Contains(view.Index);

                if (mode == Mode.Shop)
                {
                    view.Interactable = true;
                    view.SetReplaceMark(chosen);
                    view.SetSelected(false);
                    view.SetDimmed(false);
                }
                else
                {
                    bool allowed = pickable == null || pickable(view.Card);
                    view.Interactable = allowed;
                    view.SetSelected(chosen);
                    view.SetDimmed(!allowed);
                }
            }

            bool enabled;
            if (mode == Mode.Shop)
            {
                int give = gridSelection.Count;
                int take = offerSelection.Count;
                if (give == 0 && take == 0)
                {
                    confirmLabel.text = "SKIP SHOP";
                    enabled = true;
                }
                else if (give == take)
                {
                    confirmLabel.text = give == 1 ? "SWAP 1 CARD" : $"SWAP {give} CARDS";
                    enabled = true;
                }
                else
                {
                    confirmLabel.text = give > take ? $"PICK {give - take} ON OFFER" : $"PICK {take - give} OF YOURS";
                    enabled = false;
                }
            }
            else
            {
                confirmLabel.text = "CONFIRM";
                enabled = gridSelection.Count == 1;
            }

            confirmButton.interactable = enabled;
            Color c = confirmLabel.color;
            c.a = enabled ? 1f : 0.4f;
            confirmLabel.color = c;
        }

        private void OnConfirm()
        {
            if (mode == Mode.Shop)
            {
                if (gridSelection.Count != offerSelection.Count) return;
                Action<int[], int[]> callback = onShopConfirm;
                int[] give = gridSelection.ToArray();
                int[] take = offerSelection.ToArray();
                Close();
                callback?.Invoke(give, take);
            }
            else if (mode == Mode.Pick)
            {
                if (gridSelection.Count != 1) return;
                Action<int> callback = onPickConfirm;
                int picked = gridSelection[0];
                Close();
                callback?.Invoke(picked);
            }
        }

        private void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }
    }
}
