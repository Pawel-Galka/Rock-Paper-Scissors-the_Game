using System.Threading.Tasks;
using TheRPS.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheRPS.Gameplay
{
    public static class GameSession
    {
        public const string MainMenuScene = "Main_Menu";

        private const int LeaveTimeoutMs = 4000;

        private static bool leaving;

        public static async void LeaveToMainMenu()
        {
            if (leaving) return;
            leaving = true;

            try
            {
                GameManager.BotOpponent = false;

                Task leave = NetworkBootstrap.LeaveActiveSessionAsync();
                await Task.WhenAny(leave, Task.Delay(LeaveTimeoutMs));

                NetworkManager networkManager = NetworkManager.Singleton;
                if (networkManager != null)
                {
                    if (networkManager.IsListening) networkManager.Shutdown();

                    Object.DestroyImmediate(networkManager.gameObject);
                }

                SceneManager.LoadScene(MainMenuScene);
            }
            finally
            {
                leaving = false;
            }
        }
    }
}
