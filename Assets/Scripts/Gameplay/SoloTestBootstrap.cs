using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace TheRPS.Gameplay
{
    public class SoloTestBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkManager networkManagerPrefab;

        private void Start()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (NetworkManager.Singleton != null || networkManagerPrefab == null)
            {
                return;
            }

            Debug.Log("[SoloTest] RPS started directly - starting a local host with a bot opponent.");

            NetworkManager networkManager = Instantiate(networkManagerPrefab);
            var transport = networkManager.GetComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", 7777);

            GameManager.BotOpponent = true;
            networkManager.StartHost();
#endif
        }
    }
}
