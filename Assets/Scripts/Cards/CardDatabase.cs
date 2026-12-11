using System.Collections.Generic;

namespace TheRPS.Cards
{
    public enum CardType : byte
    {
        None = 0,

        Rock,
        Paper,
        Scissors,

        Pistol,
        Shuffle,
        Eye,
        Match,
        Coffin,

        BiggerRock,
        HarderPaper,
        SharperScissors,
        DoubleBarreledPistol,
        ShuffleAndDraw,
        LaserEye,
    }

    public enum CardSymbol : byte
    {
        None = 0,
        Rock,
        Paper,
        Scissors,
        Gun,
    }

    public enum CardCategory : byte
    {
        Basic,
        Special,
        Upgraded,
    }

    public readonly struct CardDefinition
    {
        public readonly CardType Type;
        public readonly string Name;
        public readonly string Description;
        public readonly CardSymbol Symbol;
        public readonly int Damage;
        public readonly CardCategory Category;

        public readonly CardType ArtType;

        public CardDefinition(CardType type, string name, string description, CardSymbol symbol, int damage,
            CardCategory category, CardType artType)
        {
            Type = type;
            Name = name;
            Description = description;
            Symbol = symbol;
            Damage = damage;
            Category = category;
            ArtType = artType;
        }

        public bool IsUpgraded => Category == CardCategory.Upgraded;

        public bool IsRpsSymbol => Symbol == CardSymbol.Rock || Symbol == CardSymbol.Paper || Symbol == CardSymbol.Scissors;
    }

    public static class CardDatabase
    {
        private static readonly Dictionary<CardType, CardDefinition> Definitions = new Dictionary<CardType, CardDefinition>
        {
            { CardType.Rock, new CardDefinition(CardType.Rock, "Rock", "Deal 5 dmg.", CardSymbol.Rock, 5, CardCategory.Basic, CardType.Rock) },
            { CardType.Paper, new CardDefinition(CardType.Paper, "Paper", "Deal 5 dmg.", CardSymbol.Paper, 5, CardCategory.Basic, CardType.Paper) },
            { CardType.Scissors, new CardDefinition(CardType.Scissors, "Scissors", "Deal 5 dmg.", CardSymbol.Scissors, 5, CardCategory.Basic, CardType.Scissors) },

            { CardType.Pistol, new CardDefinition(CardType.Pistol, "Pistol", "Deal 5 dmg. Always wins.", CardSymbol.Gun, 5, CardCategory.Special, CardType.Pistol) },
            { CardType.Shuffle, new CardDefinition(CardType.Shuffle, "Shuffling", "Shuffle your discard pile back into your deck.", CardSymbol.None, 0, CardCategory.Special, CardType.Shuffle) },
            { CardType.Eye, new CardDefinition(CardType.Eye, "Eye", "See the cards in your opponent's hand.", CardSymbol.None, 0, CardCategory.Special, CardType.Eye) },
            { CardType.Match, new CardDefinition(CardType.Match, "Match", "Burn the enemy's active card. It is removed from the game.", CardSymbol.None, 0, CardCategory.Special, CardType.Match) },
            { CardType.Coffin, new CardDefinition(CardType.Coffin, "Coffin", "Choose a card from your discard pile and play it.", CardSymbol.None, 0, CardCategory.Special, CardType.Coffin) },

            { CardType.BiggerRock, new CardDefinition(CardType.BiggerRock, "Bigger Rock", "Deal 10 dmg.", CardSymbol.Rock, 10, CardCategory.Upgraded, CardType.Rock) },
            { CardType.HarderPaper, new CardDefinition(CardType.HarderPaper, "Harder Paper", "Deal 10 dmg.", CardSymbol.Paper, 10, CardCategory.Upgraded, CardType.Paper) },
            { CardType.SharperScissors, new CardDefinition(CardType.SharperScissors, "Sharper Scissors", "Deal 10 dmg.", CardSymbol.Scissors, 10, CardCategory.Upgraded, CardType.Scissors) },
            { CardType.DoubleBarreledPistol, new CardDefinition(CardType.DoubleBarreledPistol, "Double Barrel", "Deal 10 dmg. Always wins.", CardSymbol.Gun, 10, CardCategory.Upgraded, CardType.Pistol) },
            { CardType.ShuffleAndDraw, new CardDefinition(CardType.ShuffleAndDraw, "Shuffle & Draw", "Shuffle your discard pile into your deck, then draw 1 card.", CardSymbol.None, 0, CardCategory.Upgraded, CardType.Shuffle) },
            { CardType.LaserEye, new CardDefinition(CardType.LaserEye, "Laser Eye", "See your opponent's hand and burn one card from it.", CardSymbol.None, 0, CardCategory.Upgraded, CardType.Eye) },
        };

        public static CardDefinition Get(CardType type) => Definitions[type];

        public static bool TryGet(CardType type, out CardDefinition definition) => Definitions.TryGetValue(type, out definition);

        public static CardSymbol SymbolOf(CardType type) => type == CardType.None ? CardSymbol.None : Definitions[type].Symbol;

        public static int DamageOf(CardType type) => type == CardType.None ? 0 : Definitions[type].Damage;

        public static bool IsRpsSymbol(CardType type) => type != CardType.None && Definitions[type].IsRpsSymbol;
    }
}
