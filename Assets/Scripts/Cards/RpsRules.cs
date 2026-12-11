namespace TheRPS.Cards
{
    public static class RpsRules
    {
        public static int Compare(CardSymbol a, CardSymbol b)
        {
            if (a == b) return 0;
            if (a == CardSymbol.None) return -1;
            if (b == CardSymbol.None) return 1;
            if (a == CardSymbol.Gun) return 1;
            if (b == CardSymbol.Gun) return -1;

            bool aWins =
                (a == CardSymbol.Rock && b == CardSymbol.Scissors) ||
                (a == CardSymbol.Scissors && b == CardSymbol.Paper) ||
                (a == CardSymbol.Paper && b == CardSymbol.Rock);

            return aWins ? 1 : -1;
        }
    }
}
