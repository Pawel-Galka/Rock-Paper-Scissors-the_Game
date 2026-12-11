using System.Collections.Generic;
using UnityEngine;

namespace TheRPS.UI
{
    public class HandFan : MonoBehaviour
    {
        [Tooltip("Distance between neighbouring cards.")]
        [SerializeField] private float spacing = 140f;
        [Tooltip("The whole fan never gets wider than this (cards overlap more instead).")]
        [SerializeField] private float maxWidth = 900f;
        [Tooltip("Degrees of turn per card away from the middle.")]
        [SerializeField] private float anglePerCard = 5f;
        [SerializeField] private float maxAngle = 22f;
        [Tooltip("How far the outer cards drop (per card from the middle, squared).")]
        [SerializeField] private float arc = 7f;
        [SerializeField] private float speed = 12f;

        private readonly List<RectTransform> cards = new List<RectTransform>();
        private readonly List<CardView> views = new List<CardView>();
        private readonly Dictionary<RectTransform, int> arrival = new Dictionary<RectTransform, int>();
        private int arrivals;

        private void LateUpdate()
        {
            cards.Clear();
            views.Clear();
            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf || !(child is RectTransform rect)) continue;
                if (!arrival.ContainsKey(rect)) arrival[rect] = arrivals++;
                cards.Add(rect);
            }

            cards.Sort((a, b) => Order(a).CompareTo(Order(b)));
            int count = cards.Count;
            if (count == 0) return;

            CardView hovered = null;
            foreach (RectTransform card in cards)
            {
                var view = card.GetComponent<CardView>();
                views.Add(view);
                if (view != null && view.IsHovered) hovered = view;
            }

            float step = count > 1 ? Mathf.Min(spacing, maxWidth / (count - 1)) : 0f;
            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            for (int i = 0; i < count; i++)
            {
                RectTransform card = cards[i];
                float offset = i - (count - 1) * 0.5f;
                bool up = views[i] != null && views[i] == hovered;

                card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
                Vector2 target = new Vector2(offset * step, -arc * offset * offset);
                float angle = up ? 0f : Mathf.Clamp(-offset * anglePerCard, -maxAngle, maxAngle);

                card.anchoredPosition = Vector2.Lerp(card.anchoredPosition, target, t);
                card.localRotation = Quaternion.Slerp(card.localRotation, Quaternion.Euler(0f, 0f, angle), t);
            }

            int k = 0;
            for (int i = 0; i < count; i++)
            {
                if (views[i] != null && views[i] == hovered) continue;
                if (cards[i].GetSiblingIndex() != k) cards[i].SetSiblingIndex(k);
                k++;
            }

            if (hovered != null && hovered.transform.GetSiblingIndex() != k) hovered.transform.SetSiblingIndex(k);
        }

        private int Order(RectTransform card)
        {
            var view = card.GetComponent<CardView>();
            int index = view != null ? view.Index : 0;
            return index * 10000 + arrival[card];
        }
    }
}
