using UnityEngine;

namespace TheRPS.Gameplay
{
    public readonly struct LevelDefinition
    {
        public readonly string Name;

        public readonly string Tagline;
        public readonly int StartingHp;
        public readonly int HandSize;
        public readonly float DeclareSeconds;

        public readonly int DamageMultiplier;

        public readonly Color LightTint;

        public LevelDefinition(string name, string tagline, int startingHp, int handSize, float declareSeconds,
                               int damageMultiplier, Color lightTint)
        {
            Name = name;
            Tagline = tagline;
            StartingHp = startingHp;
            HandSize = handSize;
            DeclareSeconds = declareSeconds;
            DamageMultiplier = damageMultiplier;
            LightTint = lightTint;
        }
    }

    public static class LevelDatabase
    {
        private static readonly LevelDefinition[] Levels =
        {
            new LevelDefinition("CLASSIC", "30 HP  ·  4 CARDS  ·  30 S PER TURN",
                startingHp: 30, handSize: 4, declareSeconds: 30f, damageMultiplier: 1,
                lightTint: new Color(1f, 1f, 1f)),

            new LevelDefinition("HIGH STAKES", "DOUBLE DAMAGE  ·  50 HP  ·  25 S PER TURN",
                startingHp: 50, handSize: 4, declareSeconds: 25f, damageMultiplier: 2,
                lightTint: new Color(1f, 0.82f, 0.5f)),

            new LevelDefinition("SUDDEN DEATH", "15 HP  ·  3 CARDS  ·  15 S PER TURN",
                startingHp: 15, handSize: 3, declareSeconds: 15f, damageMultiplier: 1,
                lightTint: new Color(1f, 0.45f, 0.4f)),
        };

        public static int Count => Levels.Length;

        public static int Wrap(int index) => ((index % Levels.Length) + Levels.Length) % Levels.Length;

        public static LevelDefinition Get(int index) => Levels[Wrap(index)];

        public static int Next(int index) => Wrap(index + 1);

        public static string Title(int index) => $"LEVEL {Wrap(index) + 1}  ·  {Get(index).Name}";
    }

    public static class MatchSettings
    {
        public static int LevelIndex;
    }
}
