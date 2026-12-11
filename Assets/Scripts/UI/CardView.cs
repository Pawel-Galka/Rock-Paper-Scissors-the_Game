using System;
using TheRPS.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Header("Parts")]
        [SerializeField] private RectTransform visual;
        [SerializeField] private Image art;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private GameObject damageBadge;
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private GameObject upgradedBadge;
        [SerializeField] private GameObject back;
        [SerializeField] private Image backArt;
        [SerializeField] private GameObject selectionFrame;
        [SerializeField] private GameObject replaceMark;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Look")]
        [SerializeField] private Color nameColor = new Color(0.16f, 0.14f, 0.12f, 1f);
        [SerializeField] private Color upgradedNameColor = new Color(0.78f, 0.29f, 0.04f, 1f);
        [SerializeField] private float hoverLift = 36f;
        [SerializeField] private float hoverScale = 1.08f;
        [SerializeField] private float selectedLift = 28f;
        [SerializeField] private float animationSpeed = 14f;

        public event Action<CardView> Clicked;

        public CardType Card { get; private set; }
        public int Index { get; set; }
        public bool Interactable { get; set; }

        public bool IsHovered => hovered && Interactable;

        private bool hovered;
        private bool selected;

        public void Show(CardType card, CardArtLibrary library)
        {
            Card = card;
            back.SetActive(false);

            CardDatabase.TryGet(card, out CardDefinition definition);
            art.sprite = library.GetArt(card);
            art.enabled = true;

            nameText.gameObject.SetActive(true);
            descriptionText.gameObject.SetActive(true);
            nameText.text = definition.Name;
            nameText.color = definition.IsUpgraded ? upgradedNameColor : nameColor;
            descriptionText.text = definition.Description;

            bool hasDamage = definition.Damage > 0;
            damageBadge.SetActive(hasDamage);
            if (hasDamage) damageText.text = definition.Damage.ToString();
            upgradedBadge.SetActive(definition.IsUpgraded);
        }

        public void ShowBack(CardArtLibrary library)
        {
            Card = CardType.None;
            back.SetActive(true);
            art.enabled = false;
            nameText.gameObject.SetActive(false);
            descriptionText.gameObject.SetActive(false);
            damageBadge.SetActive(false);
            upgradedBadge.SetActive(false);
            backArt.sprite = library.CardBack;
            backArt.color = Color.white;
        }

        public void SetSelected(bool value)
        {
            selected = value;
            selectionFrame.SetActive(value);
        }

        public void SetReplaceMark(bool value) => replaceMark.SetActive(value);

        public void SetDimmed(bool dimmed) => canvasGroup.alpha = dimmed ? 0.45f : 1f;

        public void ResetVisualState()
        {
            hovered = false;
            SetSelected(false);
            SetReplaceMark(false);
            SetDimmed(false);
            visual.anchoredPosition = Vector2.zero;
            visual.localScale = Vector3.one;
        }

        private void Update()
        {
            float lift = 0f;
            float scale = 1f;

            if (Interactable && hovered)
            {
                lift = hoverLift;
                scale = hoverScale;
            }
            else if (selected)
            {
                lift = selectedLift;
            }

            float t = 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime);
            visual.anchoredPosition = Vector2.Lerp(visual.anchoredPosition, new Vector2(0f, lift), t);
            visual.localScale = Vector3.Lerp(visual.localScale, Vector3.one * scale, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Interactable) Clicked?.Invoke(this);
        }
    }
}
