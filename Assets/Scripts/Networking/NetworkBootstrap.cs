using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TheRPS.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheRPS.Networking
{
    public class NetworkBootstrap : MonoBehaviour
    {
        public const string PlayerNameKey = "name";

        public const string PlayerReadyKey = "ready";

        public const string LevelKey = "level";

        public const int MaxNameLength = 16;
        public const int MaxSessionNameLength = 24;

        [SerializeField] private int maxPlayers = 2;
        [SerializeField] private string gameplaySceneName = "RPS";
        [Tooltip("Loopback port used by the offline warm-up match against the bot.")]
        [SerializeField] private ushort warmUpPort = 7778;
        [Tooltip("Seconds between START / WARM-UP and loading the match: the menu camera dives into the table meanwhile.")]
        [SerializeField] private float matchLoadDelay = 1.1f;
        [Tooltip("How many open tables the server browser asks for.")]
        [SerializeField] private int browserPageSize = 20;

        public static ISession ActiveSession { get; private set; }

        public event Action OnSessionEntered;

        public event Action OnSessionUpdated;

        public event Action<string> OnSessionClosed;

        public event Action OnStartingGame;
        public event Action<string> OnError;

        public int MaxPlayers => maxPlayers;

        private static readonly string ProcessProfile = "rps" + Guid.NewGuid().ToString("N").Substring(0, 16);

        private static Task initializeTask;
        private static Task leaveTask = Task.CompletedTask;

        public static int LobbyLevel { get; private set; }

        private ISession subscribedSession;
        private bool gameStarting;
        private bool networkCallbacksSubscribed;
        private bool levelSaveRunning;
        private int savedLevel = -1;

        private int operationId;

        private void Start()
        {
            var ownNetworkManager = GetComponent<NetworkManager>();
            if (NetworkManager.Singleton == null && ownNetworkManager != null)
            {
                ownNetworkManager.SetSingleton();
            }

            _ = EnsureInitializedSafeAsync();
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
        }

        private void OnDestroy()
        {
            DetachFromSession();
            UnsubscribeNetworkCallbacks();
        }

        private static async Task InitializeServicesAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                if (AuthenticationService.Instance.Profile != ProcessProfile)
                {
                    AuthenticationService.Instance.SwitchProfile(ProcessProfile);
                }

                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        private static async Task EnsureInitializedAsync()
        {
            if (initializeTask == null || initializeTask.IsFaulted || initializeTask.IsCanceled)
            {
                initializeTask = InitializeServicesAsync();
            }

            await initializeTask;
        }

        private static async Task EnsureInitializedSafeAsync()
        {
            try
            {
                await EnsureInitializedAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Network] Unity Services sign-in failed: {exception.Message.Split('\n')[0]}");
            }
        }

        private static async Task WaitForShutdownAsync()
        {
            while (NetworkManager.Singleton != null && NetworkManager.Singleton.ShutdownInProgress)
            {
                await Task.Yield();
            }
        }

        private static async Task PrepareForNewSessionAsync()
        {
            await EnsureInitializedAsync();

            try
            {
                await leaveTask;
            }
            catch
            {
            }

            await WaitForShutdownAsync();
        }

        public async Task<List<ISessionInfo>> QueryOpenSessionsAsync()
        {
            await EnsureInitializedAsync();

            var options = new QuerySessionsOptions
            {
                Count = browserPageSize,
                FilterOptions = new List<FilterOption>
                {
                    new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater),
                },
                SortOptions = new List<SortOption>
                {
                    new SortOption(SortOrder.Descending, SortField.CreationTime),
                },
            };

            QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(options);

            var open = new List<ISessionInfo>();
            foreach (ISessionInfo info in results.Sessions)
            {
                if (info.IsLocked || info.HasPassword) continue;
                open.Add(info);
            }

            return open;
        }

        public async void CreateSession(string sessionName, bool isPrivate, string playerName)
        {
            int operation = ++operationId;
            try
            {
                await PrepareForNewSessionAsync();
                if (operation != operationId) return;

                SessionOptions options = new SessionOptions
                {
                    Name = Clamp(sessionName, MaxSessionNameLength),
                    MaxPlayers = maxPlayers,
                    IsPrivate = isPrivate,
                    PlayerProperties = CreatePlayerProperties(playerName),
                    SessionProperties = new Dictionary<string, SessionProperty>
                    {
                        { LevelKey, new SessionProperty(LobbyLevel.ToString(), VisibilityPropertyOptions.Public) },
                    },
                }.WithRelayNetwork();

                GameManager.BotOpponent = false;
                IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options);

                if (operation != operationId)
                {
                    ActiveSession = session;
                    leaveTask = LeaveActiveSessionAsync();
                    return;
                }

                EnterSession(session);
            }
            catch (Exception exception)
            {
                if (operation != operationId) return;
                OnError?.Invoke(Describe(exception));
            }
        }

        public async void JoinSessionById(string sessionId, string playerName)
        {
            int operation = ++operationId;
            try
            {
                await PrepareForNewSessionAsync();
                if (operation != operationId) return;

                var options = new JoinSessionOptions { PlayerProperties = CreatePlayerProperties(playerName) };
                GameManager.BotOpponent = false;
                ISession session = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId, options);
                FinishJoin(session, operation);
            }
            catch (Exception exception)
            {
                if (operation != operationId) return;
                OnError?.Invoke(Describe(exception));
            }
        }

        public async void JoinSessionByCode(string code, string playerName)
        {
            int operation = ++operationId;
            try
            {
                await PrepareForNewSessionAsync();
                if (operation != operationId) return;

                var options = new JoinSessionOptions { PlayerProperties = CreatePlayerProperties(playerName) };
                GameManager.BotOpponent = false;
                ISession session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code, options);
                FinishJoin(session, operation);
            }
            catch (Exception exception)
            {
                if (operation != operationId) return;
                OnError?.Invoke(DescribeJoinByCode(exception));
            }
        }

        private static string DescribeJoinByCode(Exception exception)
        {
            for (Exception e = exception; e != null; e = e.InnerException)
            {
                bool wrongCode = e is SessionException session &&
                                 (session.Error == SessionError.SessionNotFound ||
                                  session.Error == SessionError.InvalidSessionIdentifier ||
                                  session.Error == SessionError.InvalidParameter ||
                                  e.Message.IndexOf("code", StringComparison.OrdinalIgnoreCase) >= 0);
                if (wrongCode)
                {
                    Debug.LogWarning($"[Network] Join by code failed: {e.Message.Split('\n')[0]}");
                    return "Code not found. Check it and try again.";
                }
            }

            return Describe(exception);
        }

        private void FinishJoin(ISession session, int operation)
        {
            if (operation != operationId)
            {
                ActiveSession = session;
                leaveTask = LeaveActiveSessionAsync();
                return;
            }

            EnterSession(session);
        }

        private static Dictionary<string, PlayerProperty> CreatePlayerProperties(string playerName)
        {
            return new Dictionary<string, PlayerProperty>
            {
                { PlayerNameKey, new PlayerProperty(Clamp(playerName, MaxNameLength), VisibilityPropertyOptions.Member) },
                { PlayerReadyKey, new PlayerProperty("0", VisibilityPropertyOptions.Member) },
            };
        }

        public bool IsHost => ActiveSession != null && ActiveSession.IsHost;

        public static string GetPlayerName(IReadOnlyPlayer player)
        {
            if (player != null && player.Properties != null &&
                player.Properties.TryGetValue(PlayerNameKey, out PlayerProperty property) &&
                !string.IsNullOrWhiteSpace(property.Value))
            {
                return property.Value;
            }

            return "PLAYER";
        }

        public static bool IsPlayerReady(IReadOnlyPlayer player)
        {
            return player != null && player.Properties != null &&
                   player.Properties.TryGetValue(PlayerReadyKey, out PlayerProperty property) &&
                   property.Value == "1";
        }

        public bool IsLocalPlayerReady => ActiveSession != null && IsPlayerReady(ActiveSession.CurrentPlayer);

        public static int ReadLevel(IReadOnlyDictionary<string, SessionProperty> properties)
        {
            if (properties != null && properties.TryGetValue(LevelKey, out SessionProperty property) &&
                property != null && int.TryParse(property.Value, out int index))
            {
                return LevelDatabase.Wrap(index);
            }

            return 0;
        }

        public int SessionLevel => IsHost ? LobbyLevel : ReadLevel(ActiveSession?.Properties);

        public bool CanChangeLevel => IsHost && !gameStarting && !ActiveSession.IsLocked;

        public void ChangeLevel(int delta)
        {
            if (!CanChangeLevel) return;

            LobbyLevel = LevelDatabase.Wrap(LobbyLevel + delta);
            OnSessionUpdated?.Invoke();
            SaveLevelSoon();
        }

        private async void SaveLevelSoon()
        {
            if (levelSaveRunning) return;
            levelSaveRunning = true;

            try
            {
                await Task.Delay(400);

                while (ActiveSession != null && ActiveSession.IsHost && savedLevel != LobbyLevel)
                {
                    int level = LobbyLevel;
                    IHostSession host = ActiveSession.AsHost();
                    host.SetProperty(LevelKey, new SessionProperty(level.ToString(), VisibilityPropertyOptions.Public));
                    await host.SavePropertiesAsync();
                    savedLevel = level;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Network] Could not save the level: {exception.Message.Split('\n')[0]}");
            }
            finally
            {
                levelSaveRunning = false;
            }
        }

        public bool AllPlayersReady
        {
            get
            {
                ISession session = ActiveSession;
                if (session == null || session.PlayerCount < maxPlayers) return false;

                foreach (IReadOnlyPlayer player in session.Players)
                {
                    if (!IsPlayerReady(player)) return false;
                }

                return true;
            }
        }

        public bool CanStartGame
        {
            get
            {
                NetworkManager networkManager = NetworkManager.Singleton;
                return IsHost && !gameStarting && AllPlayersReady &&
                       networkManager != null && networkManager.IsServer &&
                       networkManager.ConnectedClientsIds.Count >= maxPlayers;
            }
        }

        public async Task SetReadyAsync(bool ready)
        {
            ISession session = ActiveSession;
            if (session == null || session.CurrentPlayer == null) return;

            session.CurrentPlayer.SetProperty(PlayerReadyKey, new PlayerProperty(ready ? "1" : "0", VisibilityPropertyOptions.Member));
            try
            {
                await session.SaveCurrentPlayerDataAsync();
            }
            catch (Exception exception)
            {
                OnError?.Invoke(Describe(exception));
            }

            OnSessionUpdated?.Invoke();
        }

        public async void StartGame()
        {
            if (!CanStartGame) return;

            gameStarting = true;
            MatchSettings.LevelIndex = LobbyLevel;
            float loadAt = Time.realtimeSinceStartup + matchLoadDelay;
            OnStartingGame?.Invoke();

            IHostSession host = ActiveSession.AsHost();
            try
            {
                host.IsLocked = true;
                await host.SavePropertiesAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Network] Could not lock the session: {exception.Message.Split('\n')[0]}");
            }

            await WaitUntilRealtime(loadAt);
            if (this == null || !gameStarting) return;

            NetworkManager networkManager = NetworkManager.Singleton;
            if (networkManager == null || !networkManager.IsServer)
            {
                gameStarting = false;
                OnError?.Invoke("Lost the connection before the match started.");
                return;
            }

            SceneEventProgressStatus status =
                networkManager.SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);

            if (status != SceneEventProgressStatus.Started)
            {
                gameStarting = false;
                OnError?.Invoke($"Failed to load scene '{gameplaySceneName}': {status}");
            }
        }

        public void Shutdown()
        {
            operationId++;
            gameStarting = false;

            if (ActiveSession != null)
            {
                DetachFromSession();
                leaveTask = LeaveActiveSessionAsync();
            }
            else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

        public static async Task LeaveActiveSessionAsync()
        {
            ISession session = ActiveSession;
            ActiveSession = null;
            if (session == null) return;

            try
            {
                if (session.State == SessionState.Deleted) return;

                if (session.IsHost)
                {
                    await session.AsHost().DeleteAsync();
                }
                else
                {
                    await session.LeaveAsync();
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Network] Leaving the session: {exception.Message.Split('\n')[0]}");
            }
        }

        public async void StartWarmUp()
        {
            int operation = ++operationId;
            try
            {
                await leaveTask;
            }
            catch
            {
            }

            await WaitForShutdownAsync();
            if (operation != operationId) return;

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", warmUpPort, "127.0.0.1");

            GameManager.BotOpponent = true;
            MatchSettings.LevelIndex = 0;
            gameStarting = true;

            if (!NetworkManager.Singleton.StartHost())
            {
                GameManager.BotOpponent = false;
                gameStarting = false;
                OnError?.Invoke("Could not start the warm-up.");
                return;
            }

            OnStartingGame?.Invoke();

            await WaitUntilRealtime(Time.realtimeSinceStartup + matchLoadDelay);
            if (this == null || operation != operationId || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) return;

            SceneEventProgressStatus status =
                NetworkManager.Singleton.SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);

            if (status != SceneEventProgressStatus.Started)
            {
                Shutdown();
                GameManager.BotOpponent = false;
                OnError?.Invoke($"Failed to load scene '{gameplaySceneName}': {status}");
            }
        }

        private static async Task WaitUntilRealtime(float realtime)
        {
            while (Time.realtimeSinceStartup < realtime)
            {
                await Task.Yield();
            }
        }

        private void EnterSession(ISession session)
        {
            DetachFromSession();

            ActiveSession = session;
            subscribedSession = session;
            gameStarting = false;
            savedLevel = ReadLevel(session.Properties);
            if (session.IsHost) LobbyLevel = savedLevel;

            session.Changed += HandleSessionChanged;
            session.PlayerPropertiesChanged += HandleSessionChanged;
            session.SessionPropertiesChanged += HandleSessionChanged;
            session.PlayerJoined += HandlePlayerChanged;
            session.PlayerHasLeft += HandlePlayerChanged;
            session.RemovedFromSession += HandleRemovedFromSession;
            session.Deleted += HandleSessionDeleted;
            SubscribeNetworkCallbacks();

            Debug.Log($"[Network] {(session.IsHost ? "Hosting" : "Joined")} session '{session.Name}' (code {session.Code}).");
            OnSessionEntered?.Invoke();
        }

        private void DetachFromSession()
        {
            if (subscribedSession == null) return;

            subscribedSession.Changed -= HandleSessionChanged;
            subscribedSession.PlayerPropertiesChanged -= HandleSessionChanged;
            subscribedSession.SessionPropertiesChanged -= HandleSessionChanged;
            subscribedSession.PlayerJoined -= HandlePlayerChanged;
            subscribedSession.PlayerHasLeft -= HandlePlayerChanged;
            subscribedSession.RemovedFromSession -= HandleRemovedFromSession;
            subscribedSession.Deleted -= HandleSessionDeleted;
            subscribedSession = null;
        }

        private bool IsCurrent => subscribedSession != null && subscribedSession == ActiveSession;

        private void HandleSessionChanged()
        {
            if (IsCurrent) OnSessionUpdated?.Invoke();
        }

        private void HandlePlayerChanged(string playerId)
        {
            if (IsCurrent) OnSessionUpdated?.Invoke();
        }

        private void HandleRemovedFromSession()
        {
            if (!IsCurrent) return;
            CloseSession("You were removed from the table.");
        }

        private void HandleSessionDeleted()
        {
            if (!IsCurrent) return;
            CloseSession(IsHost ? "The table was closed." : "The host closed the table.");
        }

        private void CloseSession(string message)
        {
            DetachFromSession();
            gameStarting = false;
            leaveTask = LeaveActiveSessionAsync();
            OnSessionClosed?.Invoke(message);
        }

        private void HandleActiveSceneChanged(Scene previous, Scene next)
        {
            if (next.name == gameplaySceneName) return;

            gameStarting = false;
            if (!IsCurrent) return;

            if (IsHost) LobbyLevel = LevelDatabase.Wrap(MatchSettings.LevelIndex);
            OnSessionUpdated?.Invoke();
            _ = ReopenLobbyAsync(ActiveSession);
        }

        private async Task ReopenLobbyAsync(ISession session)
        {
            if (IsPlayerReady(session.CurrentPlayer))
            {
                await SetReadyAsync(false);
            }

            if (!session.IsHost || session != ActiveSession) return;

            try
            {
                IHostSession host = session.AsHost();
                host.IsLocked = false;
                host.SetProperty(LevelKey, new SessionProperty(LobbyLevel.ToString(), VisibilityPropertyOptions.Public));
                await host.SavePropertiesAsync();
                savedLevel = LobbyLevel;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Network] Could not reopen the table: {exception.Message.Split('\n')[0]}");
            }

            if (IsCurrent) OnSessionUpdated?.Invoke();
        }

        private void SubscribeNetworkCallbacks()
        {
            if (networkCallbacksSubscribed || NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.OnClientConnectedCallback += HandleNetworkClientsChanged;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
            networkCallbacksSubscribed = true;
        }

        private void UnsubscribeNetworkCallbacks()
        {
            if (!networkCallbacksSubscribed) return;
            networkCallbacksSubscribed = false;
            if (NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.OnClientConnectedCallback -= HandleNetworkClientsChanged;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        private void HandleNetworkClientsChanged(ulong clientId)
        {
            if (IsCurrent) OnSessionUpdated?.Invoke();
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            NetworkManager networkManager = NetworkManager.Singleton;
            if (networkManager == null || !IsCurrent) return;

            if (networkManager.IsServer)
            {
                OnSessionUpdated?.Invoke();
                return;
            }

            if (gameStarting || SceneManager.GetActiveScene().name == gameplaySceneName) return;

            string reason = networkManager.DisconnectReason;
            CloseSession(string.IsNullOrEmpty(reason) ? "Lost connection to the host." : reason);
        }

        public static string Describe(Exception exception)
        {
            string message = null;
            bool expected = true;

            for (Exception e = exception; e != null && message == null; e = e.InnerException)
            {
                switch (e)
                {
                    case LobbyServiceException lobby:
                        message = DescribeLobby(lobby);
                        break;
                    case RelayServiceException:
                        message = "Relay service error. Try again.";
                        break;
                    case AuthenticationException:
                        message = "Could not sign in to Unity services.";
                        break;
                    case SessionException session:
                        message = DescribeSession(session.Error);
                        break;
                }
            }

            if (message == null)
            {
                for (Exception e = exception; e != null && message == null; e = e.InnerException)
                {
                    if (e is RequestFailedException failed)
                    {
                        message = failed.ErrorCode switch
                        {
                            CommonErrorCodes.TransportError => "Network error. Check your connection.",
                            CommonErrorCodes.Timeout => "Network error. Check your connection.",
                            CommonErrorCodes.TooManyRequests => "Too many requests. Wait a moment.",
                            _ => "Could not reach Unity services.",
                        };
                    }
                }
            }

            if (message == null)
            {
                message = "Something went wrong. Try again.";
                expected = false;
            }

            if (expected)
            {
                Debug.LogWarning($"[Network] {message} ({exception.Message.Split('\n')[0].Trim()})");
            }
            else
            {
                Debug.LogException(exception);
            }

            return message;
        }

        private static string DescribeLobby(LobbyServiceException exception)
        {
            switch (exception.Reason)
            {
                case LobbyExceptionReason.InvalidJoinCode:
                case LobbyExceptionReason.ValidationError:
                    return "Code not found. Check it and try again.";
                case LobbyExceptionReason.LobbyNotFound:
                    return "That table no longer exists.";
                case LobbyExceptionReason.LobbyFull:
                    return "That table is full.";
                case LobbyExceptionReason.LobbyLocked:
                    return "That match has already started.";
                default:
                    return exception.ErrorCode == CommonErrorCodes.TooManyRequests
                        ? "Too many requests. Wait a moment."
                        : null;
            }
        }

        private static string DescribeSession(SessionError error)
        {
            switch (error)
            {
                case SessionError.SessionNotFound:
                case SessionError.InvalidSessionIdentifier:
                    return "That table no longer exists.";
                case SessionError.SessionDeleted:
                    return "The host closed the table.";
                case SessionError.RateLimitExceeded:
                    return "Too many requests. Wait a moment.";
                case SessionError.NotAuthorized:
                    return "Could not sign in to Unity services.";
                case SessionError.NetworkSetupFailed:
                case SessionError.NetworkManagerStartFailed:
                    return "Could not connect to the table.";
                default:
                    return null;
            }
        }

        private static string Clamp(string value, int maxLength)
        {
            value = (value ?? string.Empty).Trim();
            return value.Length > maxLength ? value.Substring(0, maxLength) : value;
        }
    }
}
