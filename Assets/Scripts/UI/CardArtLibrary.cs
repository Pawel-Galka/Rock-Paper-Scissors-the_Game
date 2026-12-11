using System;
using System.Collections.Generic;
using TheRPS.Cards;
using UnityEngine;

namespace TheRPS.UI
{
    [CreateAssetMenu(menuName = "The RPS/Card Art Library", fileName = "CardArtLibrary")]
    public class CardArtLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public CardType Card;
            public Sprite Sprite;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();
        [SerializeField] private Sprite blankCard;
        [Tooltip("Full printed card back (logo already on the paper).")]
        [SerializeField] private Sprite cardBack;

        public Sprite CardBack => cardBack != null ? cardBack : blankCard;

        public Sprite GetArt(CardType card)
        {
            if (card == CardType.None) return blankCard;

            CardType artType = CardDatabase.Get(card).ArtType;
            foreach (Entry entry in entries)
            {
                if (entry.Card == artType) return entry.Sprite;
            }

            return blankCard;
        }
    }
}
