using System.Collections.Generic;

namespace TheRPS.Cards
{
    public class PlayerDeck
    {
        private readonly List<CardType> drawPile = new List<CardType>();
        private readonly List<CardType> hand = new List<CardType>();
        private readonly List<CardType> discardPile = new List<CardType>();
        private readonly System.Random random;

        public PlayerDeck(IEnumerable<CardType> startingDeck, System.Random random)
        {
            this.random = random;
            drawPile.AddRange(startingDeck);
            Shuffle(drawPile);
        }

        public IReadOnlyList<CardType> Hand => hand;
        public int DrawCount => drawPile.Count;
        public int DiscardCount => discardPile.Count;
        public int HandCount => hand.Count;

        public bool Draw()
        {
            if (drawPile.Count == 0)
            {
                ShuffleDiscardIntoDeck();
            }

            if (drawPile.Count == 0)
            {
                return false;
            }

            int last = drawPile.Count - 1;
            hand.Add(drawPile[last]);
            drawPile.RemoveAt(last);
            return true;
        }

        public void Draw(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!Draw()) return;
            }
        }

        public void Mulligan(IReadOnlyCollection<int> handIndices)
        {
            var sorted = new List<int>(handIndices);
            sorted.Sort();
            int replaced = 0;

            for (int i = sorted.Count - 1; i >= 0; i--)
            {
                int index = sorted[i];
                if (index < 0 || index >= hand.Count) continue;
                drawPile.Add(hand[index]);
                hand.RemoveAt(index);
                replaced++;
            }

            Shuffle(drawPile);
            Draw(replaced);
        }

        public CardType TakeFromHand(int handIndex)
        {
            CardType card = hand[handIndex];
            hand.RemoveAt(handIndex);
            return card;
        }

        public void Discard(CardType card)
        {
            if (card != CardType.None)
            {
                discardPile.Add(card);
            }
        }

        public void ShuffleDiscardIntoDeck()
        {
            drawPile.AddRange(discardPile);
            discardPile.Clear();
            Shuffle(drawPile);
        }

        public bool HandContains(System.Predicate<CardType> match) => hand.Exists(match);

        public IReadOnlyList<CardType> DiscardPile => discardPile;

        public CardType TakeFromDiscard(int index)
        {
            CardType card = discardPile[index];
            discardPile.RemoveAt(index);
            return card;
        }

        public CardType DiscardFromHand(int handIndex)
        {
            CardType card = TakeFromHand(handIndex);
            discardPile.Add(card);
            return card;
        }

        public int TotalCount => hand.Count + drawPile.Count + discardPile.Count;

        public List<CardType> AllCards()
        {
            var all = new List<CardType>(TotalCount);
            all.AddRange(hand);
            all.AddRange(drawPile);
            all.AddRange(discardPile);
            return all;
        }

        public void ReplaceCard(int index, CardType card)
        {
            if (index < hand.Count)
            {
                hand[index] = card;
                return;
            }

            index -= hand.Count;
            if (index < drawPile.Count)
            {
                drawPile[index] = card;
                return;
            }

            discardPile[index - drawPile.Count] = card;
        }

        public int ApplyShopSwaps(IReadOnlyList<int> indices, IReadOnlyList<CardType> cards)
        {
            var handSlots = new List<int>();
            for (int i = 0; i < indices.Count; i++)
            {
                int index = indices[i];
                if (index < hand.Count)
                {
                    handSlots.Add(index);
                    drawPile.Add(cards[i]);
                }
                else
                {
                    ReplaceCard(index, cards[i]);
                }
            }

            if (handSlots.Count == 0) return 0;

            handSlots.Sort();
            for (int i = handSlots.Count - 1; i >= 0; i--)
            {
                hand.RemoveAt(handSlots[i]);
            }

            Shuffle(drawPile);
            Draw(handSlots.Count);
            return handSlots.Count;
        }

        private void Shuffle(List<CardType> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }
    }
}
