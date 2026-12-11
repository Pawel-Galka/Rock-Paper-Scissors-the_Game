using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheRPS.Gameplay
{
    public static class MatchRecords
    {
        public const string PrefsKey = "rps.records";

        [Serializable]
        public class RankEntry
        {
            public string Name;
            public int Wins;
        }

        [Serializable]
        public class Data
        {
            public int Played;
            public int Wins;
            public int Losses;
            public int Draws;
            public int CurrentStreak;
            public int BestStreak;
            public int ClashesWon;
            public int DamageDealt;
            public int BiggestHit;
            public int CardsPlayed;
            public int Burns;
            public List<RankEntry> Ranking = new List<RankEntry>();
        }

        private static Data cache;

        public static Data Current
        {
            get
            {
                if (cache != null) return cache;
                string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
                try
                {
                    cache = string.IsNullOrEmpty(json) ? new Data() : JsonUtility.FromJson<Data>(json);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"[MatchRecords] Could not read saved records, starting fresh: {exception.Message}");
                    cache = null;
                }

                if (cache == null) cache = new Data();
                if (cache.Ranking == null) cache.Ranking = new List<RankEntry>();
                return cache;
            }
        }

        public static event Action Changed;

        public static List<RankEntry> SortedRanking()
        {
            var list = new List<RankEntry>(Current.Ranking);
            list.Sort((a, b) => a.Wins != b.Wins ? b.Wins.CompareTo(a.Wins) : string.CompareOrdinal(a.Name, b.Name));
            return list;
        }

        public static void RecordMatch(string myName, string opponentName, int outcome, PlayerMatchStats mine)
        {
            Data data = Current;
            data.Played++;
            if (outcome > 0)
            {
                data.Wins++;
                data.CurrentStreak++;
                data.BestStreak = Mathf.Max(data.BestStreak, data.CurrentStreak);
                AddWin(myName);
            }
            else
            {
                if (outcome < 0)
                {
                    data.Losses++;
                    AddWin(opponentName);
                }
                else
                {
                    data.Draws++;
                }
                data.CurrentStreak = 0;
            }

            data.ClashesWon += mine.ClashesWon;
            data.DamageDealt += mine.DamageDealt;
            data.BiggestHit = Mathf.Max(data.BiggestHit, mine.BiggestHit);
            data.CardsPlayed += mine.CardsPlayed;
            data.Burns += mine.Burns;
            Save();
        }

        public static void Clear()
        {
            cache = new Data();
            Save();
        }

        private static void AddWin(string name)
        {
            name = (name ?? string.Empty).Trim().ToUpperInvariant();
            if (name.Length == 0) return;

            foreach (RankEntry entry in cache.Ranking)
            {
                if (entry.Name == name)
                {
                    entry.Wins++;
                    return;
                }
            }

            cache.Ranking.Add(new RankEntry { Name = name, Wins = 1 });
        }

        private static void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(cache));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
