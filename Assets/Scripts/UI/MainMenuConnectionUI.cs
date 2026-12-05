using System;
using System.Collections;
using System.Collections.Generic;
using TheRPS.Gameplay;
using TheRPS.Networking;
using TMPro;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class MainMenuConnectionUI : MonoBehaviour
    {
        public enum MenuScreen
        {
            Main,
            Browser,
            Host,
            Lobby,
            Settings,

            Starting,
        }

        private enum State
        {
            Idle,
            HostSetup,
            Creating,
            Browsing,
            Joining,
            InLobby,
            LobbyClosed,
            StartingGame,
            WarmingUp,
        }

        [Header("Networking")]
        [SerializeField] private NetworkBootstrap networkBootstrap;

        [Header("Main menu")]
        [SerializeField] private Button serverBrowserButton;
        [SerializeField] private Button hostSessionButton;
        [Tooltip("Optional: starts an offline warm-up match against the bot.")]
        [SerializeField] private Button warmUpButton;
        [SerializeField] private TMP_InputField nicknameInput;

        [Header("Host panel")]
        [SerializeField] private CanvasGroup hostPanel;
        [SerializeField] private TMP_InputField sessionNameInput;
        [SerializeField] private Toggle privateToggle;
        [SerializeField] private TextMeshProUGUI hostStatusText;
        [SerializeField] private Button createButton;
        [SerializeField] private Button hostCancelButton;

        [Header("Server browser panel")]
        [SerializeField] private CanvasGroup browserPanel;
        [SerializeField] private RectTransform sessionListContent;
        [Tooltip("Inactive row cloned for every open table. Needs child texts 'Name' and 'Players'.")]
        [SerializeField] private Button sessionRowTemplate;
        [SerializeField] private TextMeshProUGUI browserStatusText;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button browserBackButton;
        [SerializeField] private float browserRefreshSeconds = 5f;
        [Tooltip("Join by code (private tables), inside the server browser.")]
        [SerializeField] private TMP_InputField joinCodeInput;
        [SerializeField] private Button joinConnectButton;

        [Header("Settings panel")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private CanvasGroup settingsPanel;
        [SerializeField] private Button settingsBackButton;

        [Header("Lobby panel")]
        [SerializeField] private CanvasGroup lobbyPanel;
        [SerializeField] private TextMeshProUGUI lobbyTitleText;
        [SerializeField] private TextMeshProUGUI lobbySubtitleText;
        [SerializeField] private TextMeshProUGUI lobbyCodeText;
        [SerializeField] private Button lobbyCopyCodeButton;
        [SerializeField] private Button levelPrevButton;
        [SerializeField] private Button levelNextButton;
        [SerializeField] private TextMeshProUGUI levelNameText;
        [SerializeField] private TextMeshProUGUI levelTaglineText;
        [SerializeField] private RectTransform playerListContent;
        [Tooltip("Inactive row cloned for every seat. Needs child texts 'Name' and 'Ready'.")]
        [SerializeField] private GameObject playerRowTemplate;
        [SerializeField] private TextMeshProUGUI lobbyStatusText;
        [SerializeField] private Button readyButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button leaveButton;

        [Header("Look")]
        [SerializeField] private Color statusColor = new Color(0.63f, 0.63f, 0.63f, 1f);
        [SerializeField] private Color errorColor = new Color(0.94f, 0.33f, 0.31f, 1f);
        [SerializeField] private Color successColor = new Color(0.918f, 0.345f, 0.047f, 1f);
        [SerializeField] private Color nameColor = new Color(0.98f, 0.98f, 0.98f, 1f);
        [SerializeField] private Color emptySeatColor = new Color(0.25f, 0.25f, 0.27f, 1f);
        [SerializeField] private float fadeDuration = 0.2f;

        private const string AccentHex = "#EA580C";
        private const string GreyHex = "#A1A1A1";
        private const int MinJoinCodeLength = 6;

        private State state = State.Idle;
        private bool querying;
        private bool readySaving;
        private int browserQueryId;
        private string autoSessionName;
        private TextMeshProUGUI pulsingText;
        private ChatBox chat;
        private float nextRowsRefresh;
        private Coroutine copyFeedbackRoutine;
        private Coroutine autoRefreshRoutine;
        private readonly List<Button> sessionRows = new List<Button>();
        private readonly List<GameObject> playerRows = new List<GameObject>();
        private readonly Dictionary<CanvasGroup, Coroutine> fadeRoutines = new Dictionary<CanvasGroup, Coroutine>();

        private readonly Dictionary<RectTransform, Vector2> panelHomes = new Dictionary<RectTransform, Vector2>();

        private CanvasGroup[] Panels => new[] { hostPanel, browserPanel, lobbyPanel, settingsPanel };

        public MenuScreen CurrentScreen { get; private set; } = MenuScreen.Main;

        public event Action<MenuScreen> ScreenChanged;

        private void Awake()
        {
            NetworkManager live = NetworkManager.Singleton;
            if (live != null && live.TryGetComponent(out NetworkBootstrap liveBootstrap))
            {
                networkBootstrap = liveBootstrap;
            }
            else if (networkBootstrap == null)
            {
                networkBootstrap = FindFirstObjectByType<NetworkBootstrap>();
            }

            serverBrowserButton.onClick.AddListener(OnServerBrowserClicked);
            hostSessionButton.onClick.AddListener(OnHostSessionClicked);
            if (warmUpButton != null) warmUpButton.onClick.AddListener(OnWarmUpClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(OnPanelCancelClicked);

            createButton.onClick.AddListener(OnCreateClicked);
            hostCancelButton.onClick.AddListener(OnPanelCancelClicked);
            refreshButton.onClick.AddListener(RefreshBrowser);
            browserBackButton.onClick.AddListener(OnPanelCancelClicked);
            joinConnectButton.onClick.AddListener(OnConnectClicked);
            lobbyCopyCodeButton.onClick.AddListener(OnCopyCodeClicked);
            levelPrevButton.onClick.AddListener(() => networkBootstrap.ChangeLevel(-1));
            levelNextButton.onClick.AddListener(() => networkBootstrap.ChangeLevel(+1));
            readyButton.onClick.AddListener(OnReadyClicked);
            startButton.onClick.AddListener(OnStartClicked);
            leaveButton.onClick.AddListener(OnLeaveClicked);

            nicknameInput.characterLimit = NetworkBootstrap.MaxNameLength;
            nicknameInput.onValidateInput = ValidateNameChar;
            nicknameInput.onEndEdit.AddListener(OnNicknameEdited);
            nicknameInput.SetTextWithoutNotify(PlayerProfile.Nickname);

            sessionNameInput.characterLimit = NetworkBootstrap.MaxSessionNameLength;
            sessionNameInput.onValidateInput = ValidateNameChar;
            sessionNameInput.onSubmit.AddListener(_ => OnCreateClicked());

            joinCodeInput.onValidateInput = ValidateJoinCodeChar;
            joinCodeInput.onValueChanged.AddListener(_ => RefreshInteractable());
            joinCodeInput.onSubmit.AddListener(_ => OnConnectClicked());

            sessionRowTemplate.gameObject.SetActive(false);
            playerRowTemplate.SetActive(false);

            foreach (CanvasGroup panel in Panels) SetPanelImmediate(panel, false);
            RefreshInteractable();
            CreateChat();
            CreateQuitDialog();
        }

        private void CreateQuitDialog()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;

            RectTransform quit = FindRect(canvas.transform, "Btn_Quit");
            if (ConfirmDialog.Attach(quit != null ? quit.GetComponent<Button>() : null,
                    "QUIT GAME", "ARE YOU SURE YOU WANT TO LEAVE THE GAME?", "QUIT", "CANCEL", ConfirmDialog.QuitGame) == null)
            {
                Debug.LogWarning("[MainMenu] Btn_Quit not found: QUIT does nothing.", this);
            }
        }

        private void CreateChat()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;

            RectTransform quit = FindRect(canvas.transform, "Btn_Quit");
            RectTransform version = FindRect(canvas.transform, "Version_Text");
            chat = ChatBox.Create(canvas, ChatBox.FindFont(canvas.transform, "Roboto"), Nickname,
                topLimit: quit, bottomLimit: version, leftLimit: quit,
                width: 0f, fallbackHeight: 300f,
                background: new Color(0.55f, 0.55f, 0.6f, 0.1f));
        }

        private static RectTransform FindRect(Transform root, string objectName)
        {
            foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == objectName) return rect;
            }
            return null;
        }

        private void Start()
        {
            if (NetworkBootstrap.ActiveSession != null)
            {
                HandleSessionEntered();
            }
        }

        private void OnEnable()
        {
            if (networkBootstrap == null) return;
            networkBootstrap.OnSessionEntered += HandleSessionEntered;
            networkBootstrap.OnSessionUpdated += HandleSessionUpdated;
            networkBootstrap.OnSessionClosed += HandleSessionClosed;
            networkBootstrap.OnStartingGame += HandleStartingGame;
            networkBootstrap.OnError += HandleError;
        }

        private void OnDisable()
        {
            if (networkBootstrap == null) return;
            networkBootstrap.OnSessionEntered -= HandleSessionEntered;
            networkBootstrap.OnSessionUpdated -= HandleSessionUpdated;
            networkBootstrap.OnSessionClosed -= HandleSessionClosed;
            networkBootstrap.OnStartingGame -= HandleStartingGame;
            networkBootstrap.OnError -= HandleError;
        }

        private void Update()
        {
            if ((state == State.InLobby || state == State.StartingGame) && Time.unscaledTime >= nextRowsRefresh)
            {
                nextRowsRefresh = Time.unscaledTime + 0.15f;
                RefreshPlayerRows(NetworkBootstrap.ActiveSession);
            }

            if (pulsingText == null) return;

            Color c = pulsingText.color;
            c.a = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(Time.unscaledTime * 3.5f) + 1f) * 0.5f);
            pulsingText.color = c;
        }

        private void OnServerBrowserClicked()
        {
            if (IsLocked) return;

            state = State.Browsing;
            ShowOnly(browserPanel);
            ClearSessionRows();
            joinCodeInput.text = string.Empty;
            SetStatus(browserStatusText, "SEARCHING FOR TABLES...", statusColor, pulse: true);
            RefreshInteractable();

            RefreshBrowser();
            if (autoRefreshRoutine != null) StopCoroutine(autoRefreshRoutine);
            autoRefreshRoutine = StartCoroutine(AutoRefreshBrowser());
        }

        private void OnHostSessionClicked()
        {
            if (IsLocked) return;

            state = State.HostSetup;
            ShowOnly(hostPanel);

            string current = sessionNameInput.text.Trim();
            if (current.Length == 0 || current == autoSessionName)
            {
                autoSessionName = Clamp($"{Nickname}'S TABLE", NetworkBootstrap.MaxSessionNameLength);
                sessionNameInput.SetTextWithoutNotify(autoSessionName);
            }

            SetStatus(hostStatusText, "PUBLIC TABLES SHOW UP IN THE SERVER BROWSER", statusColor, pulse: false);
            RefreshInteractable();
            sessionNameInput.Select();
            sessionNameInput.ActivateInputField();
        }

        private void OnWarmUpClicked()
        {
            if (IsLocked) return;

            state = State.WarmingUp;
            ShowOnly(null);
            pulsingText = null;

            RefreshInteractable();
            networkBootstrap.StartWarmUp();
        }

        private void OnSettingsClicked()
        {
            if (IsLocked) return;

            state = State.Idle;
            pulsingText = null;
            ShowOnly(settingsPanel);
            RefreshInteractable();
        }

        private void OnPanelCancelClicked()
        {
            if (state == State.Creating || state == State.Joining)
            {
                networkBootstrap.Shutdown();
            }

            ShowOnly(null);
            pulsingText = null;
            state = State.Idle;
            RefreshInteractable();
        }

        private void OnCreateClicked()
        {
            if (state != State.HostSetup) return;

            string sessionName = sessionNameInput.text.Trim();
            if (sessionName.Length == 0)
            {
                SetStatus(hostStatusText, "GIVE YOUR TABLE A NAME", errorColor, pulse: false);
                return;
            }

            SaveNickname();
            state = State.Creating;
            SetStatus(hostStatusText, "CREATING TABLE...", statusColor, pulse: true);
            RefreshInteractable();
            networkBootstrap.CreateSession(sessionName, privateToggle.isOn, Nickname);
        }

        private async void RefreshBrowser()
        {
            if (state != State.Browsing || querying) return;

            querying = true;
            int query = ++browserQueryId;
            RefreshInteractable();

            try
            {
                List<ISessionInfo> sessions = await networkBootstrap.QueryOpenSessionsAsync();
                if (this == null || state != State.Browsing || query != browserQueryId) return;

                PopulateSessionRows(sessions);
                string message = sessions.Count == 0
                    ? "NO OPEN TABLES YET. HOST ONE!"
                    : sessions.Count == 1 ? "1 OPEN TABLE" : $"{sessions.Count} OPEN TABLES";
                SetStatus(browserStatusText, message, statusColor, pulse: false);
            }
            catch (Exception exception)
            {
                if (this == null || state != State.Browsing || query != browserQueryId) return;
                SetStatus(browserStatusText, NetworkBootstrap.Describe(exception).ToUpperInvariant(), errorColor, pulse: false);
            }
            finally
            {
                if (query == browserQueryId) querying = false;
                if (this != null) RefreshInteractable();
            }
        }

        private IEnumerator AutoRefreshBrowser()
        {
            var wait = new WaitForSecondsRealtime(browserRefreshSeconds);
            while (state == State.Browsing || state == State.Joining)
            {
                yield return wait;
                if (state == State.Browsing) RefreshBrowser();
            }

            autoRefreshRoutine = null;
        }

        private void PopulateSessionRows(List<ISessionInfo> sessions)
        {
            ClearSessionRows();

            foreach (ISessionInfo info in sessions)
            {
                Button row = Instantiate(sessionRowTemplate, sessionListContent);
                row.name = "Row_" + info.Id;
                row.gameObject.SetActive(true);

                int players = info.MaxPlayers - info.AvailableSlots;
                string tableName = string.IsNullOrWhiteSpace(info.Name) ? "UNNAMED TABLE" : info.Name.ToUpperInvariant();
                string levelName = LevelDatabase.Get(NetworkBootstrap.ReadLevel(info.Properties)).Name;
                SetChildText(row.transform, "Name", $"{tableName}  <size=55%><color={GreyHex}>{levelName}</color></size>");
                SetChildText(row.transform, "Players", $"{players}/{info.MaxPlayers}   <color={AccentHex}>JOIN</color>");

                string sessionId = info.Id;
                string sessionName = info.Name;
                row.onClick.AddListener(() => OnSessionRowClicked(sessionId, sessionName));
                sessionRows.Add(row);
            }
        }

        private void ClearSessionRows()
        {
            foreach (Button row in sessionRows)
            {
                if (row != null) Destroy(row.gameObject);
            }

            sessionRows.Clear();
        }

        private void OnSessionRowClicked(string sessionId, string sessionName)
        {
            if (state != State.Browsing) return;

            SaveNickname();
            state = State.Joining;
            browserQueryId++;
            querying = false;
            SetStatus(browserStatusText, $"JOINING {sessionName.ToUpperInvariant()}...", statusColor, pulse: true);
            RefreshInteractable();
            networkBootstrap.JoinSessionById(sessionId, Nickname);
        }

        private void OnConnectClicked()
        {
            if (state != State.Browsing) return;

            string code = joinCodeInput.text.Trim().ToUpperInvariant();
            if (code.Length < MinJoinCodeLength)
            {
                SetStatus(browserStatusText, "TABLE CODES HAVE AT LEAST 6 CHARACTERS", errorColor, pulse: false);
                return;
            }

            SaveNickname();
            state = State.Joining;
            browserQueryId++;
            querying = false;
            SetStatus(browserStatusText, $"JOINING TABLE {code}...", statusColor, pulse: true);
            RefreshInteractable();
            networkBootstrap.JoinSessionByCode(code, Nickname);
        }

        private async void OnReadyClicked()
        {
            if (state != State.InLobby || readySaving) return;

            readySaving = true;
            RefreshInteractable();
            await networkBootstrap.SetReadyAsync(!networkBootstrap.IsLocalPlayerReady);
            readySaving = false;

            if (this != null) RefreshLobby();
        }

        private void OnStartClicked()
        {
            if (state != State.InLobby || !networkBootstrap.CanStartGame) return;
            networkBootstrap.StartGame();
        }

        private void OnLeaveClicked()
        {
            if (state == State.StartingGame) return;

            if (state == State.InLobby)
            {
                networkBootstrap.Shutdown();
            }

            ShowOnly(null);
            pulsingText = null;
            state = State.Idle;
            RefreshInteractable();
        }

        private void OnCopyCodeClicked()
        {
            string code = NetworkBootstrap.ActiveSession?.Code;
            if (string.IsNullOrEmpty(code)) return;

            GUIUtility.systemCopyBuffer = code;
            if (copyFeedbackRoutine != null) StopCoroutine(copyFeedbackRoutine);
            copyFeedbackRoutine = StartCoroutine(CopyFeedback());
        }

        private void RefreshLobby()
        {
            ISession session = NetworkBootstrap.ActiveSession;

            if (session != null)
            {
                lobbyTitleText.text = string.IsNullOrWhiteSpace(session.Name) ? "LOBBY" : session.Name.ToUpperInvariant();
                lobbySubtitleText.text = session.IsPrivate
                    ? "PRIVATE TABLE  -  PLAYERS JOIN WITH THE CODE"
                    : "PUBLIC TABLE  -  LISTED IN THE SERVER BROWSER";
                lobbyCodeText.text = string.IsNullOrEmpty(session.Code) ? "------" : session.Code;

                int level = networkBootstrap.SessionLevel;
                LevelDefinition definition = LevelDatabase.Get(level);
                levelNameText.text = $"{level + 1}. {definition.Name}";
                levelTaglineText.text = definition.Tagline;
                levelPrevButton.gameObject.SetActive(session.IsHost);
                levelNextButton.gameObject.SetActive(session.IsHost);
            }

            RefreshPlayerRows(session);

            if (state == State.InLobby || state == State.StartingGame)
            {
                UpdateLobbyStatus(session);
            }

            SetButtonLabel(readyButton, networkBootstrap.IsLocalPlayerReady ? "NOT READY" : "READY");
            startButton.gameObject.SetActive(session == null ? startButton.gameObject.activeSelf : session.IsHost);
            SetButtonLabel(leaveButton, state == State.LobbyClosed ? "BACK" : "LEAVE");
            RefreshInteractable();
        }

        private void RefreshPlayerRows(ISession session)
        {
            int seats = networkBootstrap.MaxPlayers;
            while (playerRows.Count < seats)
            {
                GameObject row = Instantiate(playerRowTemplate, playerListContent);
                row.name = "PlayerRow_" + playerRows.Count;
                row.SetActive(true);
                playerRows.Add(row);
            }

            IReadOnlyList<IReadOnlyPlayer> players = session != null && state != State.LobbyClosed ? session.Players : null;
            string localId = session?.CurrentPlayer?.Id;

            for (int i = 0; i < playerRows.Count; i++)
            {
                Transform row = playerRows[i].transform;
                TextMeshProUGUI nameText = row.Find("Name").GetComponent<TextMeshProUGUI>();
                TextMeshProUGUI readyText = row.Find("Ready").GetComponent<TextMeshProUGUI>();
                Image accent = row.Find("Accent")?.GetComponent<Image>();
                bool occupied = players != null && i < players.Count;
                if (accent != null) accent.color = occupied ? successColor : emptySeatColor;

                if (occupied)
                {
                    IReadOnlyPlayer player = players[i];
                    string tags = string.Empty;
                    if (player.Id == session.Host) tags += "   HOST";
                    if (player.Id == localId) tags += "   YOU";

                    string playerName = NetworkBootstrap.GetPlayerName(player);
                    string dots = ChatService.IsNameTyping(playerName)
                        ? $"   <size=70%><color={GreyHex}>{ChatService.TypingDots(Time.unscaledTime)}</color></size>"
                        : string.Empty;
                    nameText.text = playerName.ToUpperInvariant() +
                                    (tags.Length > 0 ? $"<size=60%><color={AccentHex}>{tags}</color></size>" : string.Empty) + dots;
                    nameText.color = nameColor;

                    bool ready = NetworkBootstrap.IsPlayerReady(player);
                    readyText.text = ready ? "READY" : "NOT READY";
                    readyText.color = ready ? successColor : statusColor;
                }
                else
                {
                    nameText.text = "EMPTY SEAT";
                    nameText.color = emptySeatColor;
                    readyText.text = string.Empty;
                }
            }
        }

        private void UpdateLobbyStatus(ISession session)
        {
            bool starting = state == State.StartingGame || session != null && session.IsLocked;
            SetScreen(starting ? MenuScreen.Starting : MenuScreen.Lobby);

            if (starting)
            {
                SetStatus(lobbyStatusText, "STARTING THE MATCH...", successColor, pulse: true);
            }
            else if (session == null || session.PlayerCount < networkBootstrap.MaxPlayers)
            {
                SetStatus(lobbyStatusText, "WAITING FOR AN OPPONENT...", statusColor, pulse: true);
            }
            else if (!networkBootstrap.AllPlayersReady)
            {
                SetStatus(lobbyStatusText, "WAITING FOR EVERYONE TO BE READY", statusColor, pulse: false);
            }
            else if (session.IsHost)
            {
                SetStatus(lobbyStatusText,
                    networkBootstrap.CanStartGame ? "EVERYONE IS READY. START THE MATCH!" : "CONNECTING PLAYERS...",
                    successColor, pulse: !networkBootstrap.CanStartGame);
            }
            else
            {
                SetStatus(lobbyStatusText, "WAITING FOR THE HOST TO START...", successColor, pulse: true);
            }
        }

        private void HandleSessionEntered()
        {
            if (autoRefreshRoutine != null)
            {
                StopCoroutine(autoRefreshRoutine);
                autoRefreshRoutine = null;
            }

            state = State.InLobby;
            readySaving = false;
            SetCopyLabel("COPY CODE");
            ShowOnly(lobbyPanel);
            RefreshLobby();
        }

        private void HandleSessionUpdated()
        {
            if (state == State.InLobby || state == State.StartingGame)
            {
                RefreshLobby();
            }
        }

        private void HandleSessionClosed(string message)
        {
            if (state != State.InLobby && state != State.StartingGame)
            {
                Debug.LogWarning($"[MainMenu] {message}");
                return;
            }

            state = State.LobbyClosed;
            SetStatus(lobbyStatusText, message.ToUpperInvariant(), errorColor, pulse: false);
            RefreshLobby();
        }

        private void HandleStartingGame()
        {
            if (state == State.WarmingUp) return;

            state = State.StartingGame;
            RefreshLobby();
        }

        private void HandleError(string message)
        {
            string text = message.ToUpperInvariant();

            switch (state)
            {
                case State.Creating:
                    SetStatus(hostStatusText, text, errorColor, pulse: false);
                    state = State.HostSetup;
                    break;

                case State.Joining:

                    state = State.Browsing;
                    SetStatus(browserStatusText, text, errorColor, pulse: false);
                    if (autoRefreshRoutine == null) autoRefreshRoutine = StartCoroutine(AutoRefreshBrowser());
                    break;

                case State.StartingGame:
                    state = State.InLobby;
                    RefreshLobby();
                    SetStatus(lobbyStatusText, text, errorColor, pulse: false);
                    break;

                case State.InLobby:
                    SetStatus(lobbyStatusText, text, errorColor, pulse: false);
                    break;

                case State.WarmingUp:
                    Debug.LogWarning($"[MainMenu] Warm-up failed: {message}");
                    state = State.Idle;
                    SetScreen(MenuScreen.Main);
                    break;

                default:
                    Debug.LogWarning($"[MainMenu] {message}");
                    break;
            }

            RefreshInteractable();
        }

        private string Nickname
        {
            get
            {
                string value = nicknameInput.text.Trim();
                return value.Length > 0 ? value : PlayerProfile.Nickname;
            }
        }

        private void OnNicknameEdited(string value)
        {
            if (value.Trim().Length == 0)
            {
                nicknameInput.SetTextWithoutNotify(PlayerProfile.Nickname);
                return;
            }

            SaveNickname();
        }

        private void SaveNickname()
        {
            PlayerProfile.Save(nicknameInput.text);
            if (chat != null) chat.LocalName = Nickname;
        }

        private bool IsLocked =>
            state == State.Creating || state == State.Joining || state == State.InLobby ||
            state == State.LobbyClosed || state == State.StartingGame || state == State.WarmingUp;

        private void RefreshInteractable()
        {
            bool locked = IsLocked;
            SetButton(serverBrowserButton, !locked);
            SetButton(hostSessionButton, !locked);
            if (warmUpButton != null) SetButton(warmUpButton, !locked);
            if (settingsButton != null) SetButton(settingsButton, !locked);
            nicknameInput.interactable = !locked;

            sessionNameInput.interactable = state == State.HostSetup;
            privateToggle.interactable = state == State.HostSetup;
            SetButton(createButton, state == State.HostSetup);
            SetButton(hostCancelButton, state == State.HostSetup || state == State.Creating);

            bool browsing = state == State.Browsing;
            SetButton(refreshButton, browsing && !querying);
            SetButton(browserBackButton, browsing || state == State.Joining);
            foreach (Button row in sessionRows)
            {
                if (row != null) SetButton(row, browsing);
            }

            joinCodeInput.interactable = browsing;
            SetButton(joinConnectButton, browsing && joinCodeInput.text.Trim().Length >= MinJoinCodeLength);

            ISession session = NetworkBootstrap.ActiveSession;
            bool inLobby = state == State.InLobby && session != null;
            SetButton(readyButton, inLobby && !readySaving && !session.IsLocked);
            SetButton(startButton, inLobby && networkBootstrap.CanStartGame);
            SetButton(leaveButton, state == State.InLobby || state == State.LobbyClosed);
            SetButton(lobbyCopyCodeButton, inLobby && !string.IsNullOrEmpty(session.Code));
            SetButton(levelPrevButton, inLobby && networkBootstrap.CanChangeLevel);
            SetButton(levelNextButton, inLobby && networkBootstrap.CanChangeLevel);
        }

        private static void SetButton(Button button, bool interactable)
        {
            if (button == null) return;

            button.interactable = interactable;
            foreach (TextMeshProUGUI label in button.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                Color c = label.color;
                c.a = interactable ? 1f : 0.3f;
                label.color = c;
            }
        }

        private static void SetButtonLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text != null) text.text = label;
        }

        private static void SetChildText(Transform parent, string child, string value)
        {
            Transform target = parent.Find(child);
            if (target != null && target.TryGetComponent(out TextMeshProUGUI text)) text.text = value;
        }

        private void SetStatus(TextMeshProUGUI target, string message, Color color, bool pulse)
        {
            target.text = message;
            target.color = color;

            if (pulse)
            {
                pulsingText = target;
            }
            else if (pulsingText == target)
            {
                pulsingText = null;
            }
        }

        private void SetCopyLabel(string label) => SetButtonLabel(lobbyCopyCodeButton, label);

        private IEnumerator CopyFeedback()
        {
            SetCopyLabel("COPIED!");
            yield return new WaitForSecondsRealtime(1.5f);
            SetCopyLabel("COPY CODE");
            copyFeedbackRoutine = null;
        }

        private static char ValidateNameChar(string text, int charIndex, char addedChar)
        {
            char upper = char.ToUpperInvariant(addedChar);
            bool allowed = upper >= 'A' && upper <= 'Z' || char.IsDigit(upper) ||
                           upper == ' ' || upper == '-' || upper == '_' || upper == '\'' || upper == '!' || upper == '.';
            return allowed ? upper : '\0';
        }

        private static char ValidateJoinCodeChar(string text, int charIndex, char addedChar)
        {
            char upper = char.ToUpperInvariant(addedChar);
            return upper >= 'A' && upper <= 'Z' || upper >= '0' && upper <= '9' ? upper : '\0';
        }

        private static string Clamp(string value, int maxLength) =>
            value.Length > maxLength ? value.Substring(0, maxLength) : value;

        private void ShowOnly(CanvasGroup visible)
        {
            foreach (CanvasGroup panel in Panels)
            {
                ShowPanel(panel, panel == visible);
            }

            if (state == State.WarmingUp || state == State.StartingGame) SetScreen(MenuScreen.Starting);
            else if (visible == null) SetScreen(MenuScreen.Main);
            else if (visible == browserPanel) SetScreen(MenuScreen.Browser);
            else if (visible == hostPanel) SetScreen(MenuScreen.Host);
            else if (visible == lobbyPanel) SetScreen(MenuScreen.Lobby);
            else if (visible == settingsPanel) SetScreen(MenuScreen.Settings);
        }

        private void SetScreen(MenuScreen screen)
        {
            if (CurrentScreen == screen) return;
            CurrentScreen = screen;
            ScreenChanged?.Invoke(screen);
        }

        private void ShowPanel(CanvasGroup panel, bool visible)
        {
            if (panel == null) return;

            if (fadeRoutines.TryGetValue(panel, out Coroutine running) && running != null)
            {
                StopCoroutine(running);
            }

            if (!visible && !panel.gameObject.activeSelf)
            {
                SetPanelImmediate(panel, false);
                return;
            }

            fadeRoutines[panel] = StartCoroutine(Fade(panel, visible));
        }

        private IEnumerator Fade(CanvasGroup panel, bool visible)
        {
            if (visible) panel.gameObject.SetActive(true);
            panel.interactable = visible;
            panel.blocksRaycasts = visible;

            float from = panel.alpha;
            float to = visible ? 1f : 0f;
            RectTransform rect = (RectTransform)panel.transform;
            if (!panelHomes.TryGetValue(rect, out Vector2 home)) panelHomes[rect] = home = rect.anchoredPosition;

            float duration = visible ? fadeDuration * 1.6f : fadeDuration;
            float slideFrom = visible ? 60f : 0f;
            float slideTo = visible ? 0f : -30f;
            float t = 0f;

            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / duration);
                float k = visible ? 1f - (1f - p) * (1f - p) * (1f - p) : Mathf.SmoothStep(0f, 1f, p);
                panel.alpha = Mathf.Lerp(from, to, k);
                rect.localScale = Vector3.one * Mathf.Lerp(visible ? 0.97f : 1f, visible ? 1f : 0.97f, k);
                rect.anchoredPosition = home + Vector2.right * Mathf.Lerp(slideFrom, slideTo, k);
                yield return null;
            }

            panel.alpha = to;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = home;
            if (!visible) panel.gameObject.SetActive(false);
        }

        private static void SetPanelImmediate(CanvasGroup panel, bool visible)
        {
            if (panel == null) return;
            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
            panel.gameObject.SetActive(visible);
        }
    }
}
