using Unity.Netcode;
using UnityEngine;

namespace TheRPS.Networking
{
    [DefaultExecutionOrder(-1000)]
    public class NetworkManagerActivator : MonoBehaviour
    {
        [Tooltip("The scene's NetworkManager object (inactive in the scene).")]
        [SerializeField] private GameObject networkManagerObject;

        private void Awake()
        {
            if (networkManagerObject == null) return;

            NetworkManager existing = NetworkManager.Singleton;
            if (existing != null && existing.gameObject != networkManagerObject)
            {
                Destroy(networkManagerObject);
            }
            else
            {
                networkManagerObject.SetActive(true);
            }
        }
    }
}
