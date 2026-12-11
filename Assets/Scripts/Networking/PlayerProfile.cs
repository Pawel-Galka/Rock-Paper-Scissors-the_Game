using UnityEngine;

namespace TheRPS.Networking
{
    public static class PlayerProfile
    {
        public const string NicknamePrefsKey = "rps.nickname";

        private static string current;

        public static string Nickname
        {
            get
            {
                if (!string.IsNullOrEmpty(current)) return current;

                string saved = PlayerPrefs.GetString(NicknamePrefsKey, string.Empty).Trim();
                if (saved.Length > 0)
                {
                    current = saved;
                    return current;
                }

                string generated = "PLAYER-" + Random.Range(1000, 10000);
                Save(generated);
                return generated;
            }
        }

        public static void Save(string nickname)
        {
            nickname = (nickname ?? string.Empty).Trim();
            if (nickname.Length == 0) return;

            current = nickname;
            PlayerPrefs.SetString(NicknamePrefsKey, nickname);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => current = null;
    }
}
