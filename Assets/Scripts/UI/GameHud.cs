using System.Collections;
using System.Collections.Generic;
using TheRPS.Audio;
using TheRPS.Cards;
using TheRPS.Gameplay;
using TheRPS.Presentation;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.UI
{
    public class GameHud : MonoBehaviour
    {
        public static readonly string[] StatNames =
        {
            "HP LEFT", "CLASHES WON", "DAMAGE DEALT", "BIGGEST HIT", "CARDS PLAYED", "CARDS BURNED",
        };

        [Header("Cards")]
        [SerializeField] private CardArtLibrary library;
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private RectTransform myHandRow;
        [SerializeField] private RectTransform opponentHandRow;
        [SerializeField] private CardView mySlotCard;
        [SerializeField] private CardView opponentSlotCard;
        [SerializeField] private TextMeshProUGUI mySlotLabel;
        [SerializeField] private TextMeshProUGUI opponentSlotLabel;
        [SerializeField] private TextMeshProUGUI opponentHandLabel;

        [Header("Players")]
        [SerializeField] private Image myHpFill;
        [SerializeField] private TextMeshProUGUI myNameText;
        [SerializeField] private TextMeshProUGUI myHpText;
        [SerializeField] private TextMeshProUGUI myStatsText;
        [SerializeField] private TextMeshProUGUI myPotText;
        [SerializeField] private Image opponentHpFill;
        [SerializeField] private TextMeshProUGUI opponentNameText;
        [SerializeField] private TextMeshProUGUI opponentHpText;
        [SerializeField] private TextMeshProUGUI opponentStatsText;
        [SerializeField] private TextMeshProUGUI opponentPotText;
        [SerializeField] private TextMeshProUGUI opponentStatusText;

        [Header("Round")]
        [SerializeField] private TextMeshProUGUI roundText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI phaseText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Image timerFill;

        [Header("Center")]
        [SerializeField] private CanvasGroup resultGroup;
        [SerializeField] private TextMeshProUGUI resultTitle;
        [SerializeField] private TextMeshProUGUI resultSubtitle;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionLabel;

        [Header("Overlays")]
        [SerializeField] private CanvasGroup waitingOverlay;
        [SerializeField] private CanvasGroup gameOverOverlay;
        [SerializeField] private TextMeshProUGUI gameOverTitle;
        [SerializeField] private TextMeshProUGUI gameOverSubtitle;
        [SerializeField] private Button gameOverMenuButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private CardPickerPanel picker;

        [Header("Summary and vote")]
        [SerializeField] private RectTransform gameOverPanel;
        [SerializeField] private GameObject summaryGroup;
        [SerializeField] private GameObject voteGroup;
        [SerializeField] private TextMeshProUGUI summaryInfoText;
        [SerializeField] private TextMeshProUGUI statsMineHeader;
        [SerializeField] private TextMeshProUGUI statsTheirsHeader;
        [SerializeField] private TextMeshProUGUI[] statMine;
        [SerializeField] private TextMeshProUGUI[] statTheirs;
        [SerializeField] private TextMeshProUGUI statsFooter;
        [SerializeField] private TextMeshProUGUI voteStatusText;
        [SerializeField] private Button rematchButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Vector2 summaryPanelSize = new Vector2(1040, 840);
        [SerializeField] private Vector2 compactPanelSize = new Vector2(760, 420);

        [Header("Look")]
        [SerializeField] private Color accent = new Color(0.918f, 0.345f, 0.047f, 1f);
        [SerializeField] private Color good = new Color(0.36f, 0.78f, 0.42f, 1f);
        [SerializeField] private Color bad = new Color(0.94f, 0.33f, 0.31f, 1f);
        [SerializeField] private Color muted = new Color(0.63f, 0.63f, 0.63f, 1f);

        [Header("Feel")]
        [Tooltip("Seconds after the reveal when the result lands if the scene has no 3D hands (otherwise synced to their countdown).")]
        [SerializeField] private float impactDelayWithoutHands = 0.3f;
        [SerializeField] private Color hitFlashColor = new Color(0.85f, 0.05f, 0.05f, 0.38f);

        private readonly List<CardView> myHand = new List<CardView>();
        private readonly List<CardView> opponentHand = new List<CardView>();
        private readonly HashSet<int> mulliganSelection = new HashSet<int>();

        private GameManager game;
        private int selectedIndex = -1;
        private bool mulliganSubmitted;
        private CardType myPendingCard = CardType.None;
        private GamePhase lastPhase = (GamePhase)255;
        private bool lastDeclared;
        private float phaseDuration;
        private int lastOpponentHandCount = -1;
        private bool opponentHandDirty = true;
        private float displayedMyHp = -1f;
        private float displayedOpponentHp = -1f;
        private float resultShownAt;
        private bool connectionLost;
        private float nextSummaryUpdate;
        private readonly Dictionary<Button, (Color image, ColorBlock colors)> voteButtonLooks =
            new Dictionary<Button, (Color image, ColorBlock colors)>();

        private bool summaryUiReady;

        private HandPuppet anyHand;
        private Coroutine clashRoutine;
        private float hpHoldUntil;
        private Image myHpGhost;
        private Image opponentHpGhost;
        private float myGhostDelayUntil;
        private float opponentGhostDelayUntil;
        private Image screenFlash;
        private ChatBox chat;
        private readonly Dictionary<Transform, Coroutine> tweens = new Dictionary<Transform, Coroutine>();
        private readonly Dictionary<Transform, (Vector3 position, Vector3 scale, Quaternion rotation)> tweenRest =
            new Dictionary<Transform, (Vector3 position, Vector3 scale, Quaternion rotation)>();

        private void Awake()
        {
            actionButton.onClick.AddListener(OnActionClicked);
            gameOverMenuButton.onClick.AddListener(GameSession.LeaveToMainMenu);

            if (ConfirmDialog.Attach(leaveButton, "LEAVE TABLE", "ARE YOU SURE YOU WANT TO LEAVE TO THE MAIN MENU?",
                    "LEAVE", "STAY", GameSession.LeaveToMainMenu, myStatsText != null ? myStatsText.font : null) == null)
            {
                leaveButton.onClick.AddListener(GameSession.LeaveToMainMenu);
            }
            summaryUiReady = gameOverPanel != null && summaryGroup != null && voteGroup != null &&
                             summaryInfoText != null && statsMineHeader != null && statsTheirsHeader != null &&
                             statMine != null && statTheirs != null && statsFooter != null && voteStatusText != null &&
                             rematchButton != null && nextLevelButton != null && lobbyButton != null;
            if (summaryUiReady)
            {
                rematchButton.onClick.AddListener(() => OnVoteClicked(PostMatchChoice.Rematch));
                nextLevelButton.onClick.AddListener(() => OnVoteClicked(PostMatchChoice.NextLevel));
                lobbyButton.onClick.AddListener(() => OnVoteClicked(PostMatchChoice.Lobby));
                foreach (Button button in new[] { rematchButton, nextLevelButton, lobbyButton })
                {
                    voteButtonLooks[button] = (button.targetGraphic != null ? button.targetGraphic.color : Color.white, button.colors);
                }
            }
            else
            {
                Debug.LogError("[GameHud] Match summary UI is not wired up. Run Tools/RPS/Build Match Summary UI.", this);
            }

            mySlotCard.Interactable = false;
            opponentSlotCard.Interactable = false;
            SetGroup(resultGroup, false);
            SetGroup(gameOverOverlay, false);
            SetGroup(waitingOverlay, true);
            ShowSlot(mySlotCard, mySlotLabel, CardType.None, false, "");
            ShowSlot(opponentSlotCard, opponentSlotLabel, CardType.None, false, "");
            CreateJuiceVisuals();
        }

        private void CreateJuiceVisuals()
        {
            myHpGhost = CreateGhost(myHpFill);
            opponentHpGhost = CreateGhost(opponentHpFill);

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            if (canvas == null) return;

            var myPanel = PanelOf(myHpFill) as RectTransform;
            chat = ChatBox.Create(canvas, myStatsText != null ? myStatsText.font : null, MyName,
                topLimit: null, bottomLimit: myPanel, leftLimit: myPanel, width: 460f, fallbackHeight: 320f);
            var flashObject = new GameObject("Hit Flash", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)flashObject.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            screenFlash = flashObject.GetComponent<Image>();
            screenFlash.raycastTarget = false;
            screenFlash.color = Clear(hitFlashColor);
        }

        private static Image CreateGhost(Image fill)
        {
            if (fill == null) return null;
            GameObject copy = Instantiate(fill.gameObject, fill.transform.parent);
            copy.name = "Fill Ghost";
            foreach (Transform child in copy.transform) Destroy(child.gameObject);
            copy.transform.SetSiblingIndex(fill.transform.GetSiblingIndex());

            if (fill.transform.parent.TryGetComponent(out Image track) && track.sprite == null) track.color = new Color(0.25f, 0.25f, 0.27f, 1f);

            Image ghost = copy.GetComponent<Image>();
            ghost.color = new Color(1f, 0.93f, 0.8f, 0.85f);
            ghost.raycastTarget = false;
            return ghost;
        }

        private static Transform PanelOf(Image fill)
        {
            if (fill == null || fill.transform.parent == null) return null;
            return fill.transform.parent.parent;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Bind(GameManager manager)
        {
            game = manager;
            game.HandChanged += RebuildMyHand;
            game.OpponentHandRevealed += MarkOpponentHandDirty;
            game.ClashResolved += ShowClash;
            game.PhaseChanged += OnPhaseChanged;
            RebuildMyHand();
        }

        private void Unbind()
        {
            if (game == null) return;
            game.HandChanged -= RebuildMyHand;
            game.OpponentHandRevealed -= MarkOpponentHandDirty;
            game.ClashResolved -= ShowClash;
            game.PhaseChanged -= OnPhaseChanged;
            game = null;
        }

        private void Update()
        {
            if (game == null && GameManager.Instance != null && GameManager.Instance.IsSpawned)
            {
                Bind(GameManager.Instance);
            }

            if (HandleConnectionLost()) return;
            if (game == null || !game.IsSpawned) return;

            int me = game.LocalSlot;
            if (me < 0 || game.Phase == GamePhase.WaitingForPlayers)
            {
                SetGroup(waitingOverlay, true);
                return;
            }

            SetGroup(waitingOverlay, false);
            int opponent = 1 - me;
            PlayerPublicState myState = game.GetPlayer(me);
            PlayerPublicState opponentState = game.GetPlayer(opponent);

            if (game.Phase != lastPhase)
            {
                OnPhaseChanged(game.Phase);
            }

            if (myState.Declared != lastDeclared)
            {
                lastDeclared = myState.Declared;
                RefreshHandInteractivity();
            }

            UpdatePlayerPanels(myState, opponentState);
            UpdateRoundInfo(myState, opponentState);
            UpdateOpponentHand(opponentState);
            UpdateSlots(opponentState);
            UpdateActionButton(myState);
            UpdateGameOver(me, myState, opponentState);
            UpdatePicker();

            if (resultGroup.alpha > 0f && game.Phase != GamePhase.Reveal && Time.time - resultShownAt > 1.5f)
            {
                resultGroup.alpha = Mathf.MoveTowards(resultGroup.alpha, 0f, Time.deltaTime * 3f);
            }
        }

        private bool HandleConnectionLost()
        {
            NetworkManager networkManager = NetworkManager.Singleton;
            bool connected = networkManager != null && networkManager.IsListening;
            if (connected) return false;
            if (connectionLost) return true;
            connectionLost = true;

            if (summaryUiReady && gameOverOverlay.alpha > 0f && summaryGroup.activeSelf)
            {
                SetVoteStatus("THE HOST LEFT THE TABLE  ·  NO MORE VOTING", bad);
                SetVoteButtons(PostMatchChoice.None, PostMatchChoice.None, canPlayOn: false, canLobby: false);
            }
            else if (game == null && networkManager == null)
            {
                ShowGameOver("NO CONNECTION", "START THE GAME FROM THE MAIN MENU", muted, withSummary: false);
            }
            else
            {
                ShowGameOver("CONNECTION LOST", "THE HOST LEFT THE TABLE", muted, withSummary: false);
            }

            return true;
        }

        private string MyName => game != null && game.LocalSlot >= 0 ? game.GetPlayerName(game.LocalSlot) : "YOU";

        private string OpponentName => game != null && game.LocalSlot >= 0 ? game.GetPlayerName(1 - game.LocalSlot) : "OPPONENT";

        private static void SetLabel(TextMeshProUGUI label, string value)
        {
            if (label != null && label.text != value) label.text = value;
        }

        private void UpdatePlayerPanels(PlayerPublicState mine, PlayerPublicState theirs)
        {
            SetLabel(myNameText, MyName);
            SetLabel(opponentNameText, OpponentName);
            if (chat != null) chat.LocalName = MyName;

            bool hold = Time.time < hpHoldUntil && displayedMyHp >= 0f;
            if (!hold)
            {
                displayedMyHp = AnimateHp(displayedMyHp, mine.Hp);
                displayedOpponentHp = AnimateHp(displayedOpponentHp, theirs.Hp);
            }

            SetBar(myHpFill, mine.MaxHp > 0 ? displayedMyHp / mine.MaxHp : 0f);
            SetBar(opponentHpFill, theirs.MaxHp > 0 ? displayedOpponentHp / theirs.MaxHp : 0f);
            UpdateGhost(myHpGhost, myHpFill, myGhostDelayUntil);
            UpdateGhost(opponentHpGhost, opponentHpFill, opponentGhostDelayUntil);
            myHpText.text = $"{Mathf.CeilToInt(displayedMyHp)} / {mine.MaxHp}";
            opponentHpText.text = $"{Mathf.CeilToInt(displayedOpponentHp)} / {theirs.MaxHp}";

            myStatsText.text = $"DECK {mine.DeckCount}   ·   DISCARD {mine.DiscardCount}";
            opponentStatsText.text = $"DECK {theirs.DeckCount}   ·   DISCARD {theirs.DiscardCount}   ·   HAND {theirs.HandCount}";

            myPotText.text = mine.Pot > 0 ? $"STACKED +{mine.Pot} DMG" : "";
            opponentPotText.text = theirs.Pot > 0 ? $"STACKED +{theirs.Pot} DMG" : "";
        }

        private static float AnimateHp(float shown, int target)
        {
            if (shown < 0f) return target;
            return Mathf.MoveTowards(shown, target, Time.deltaTime * 20f);
        }

        private static void UpdateGhost(Image ghost, Image fill, float delayUntil)
        {
            if (ghost == null) return;
            if (ghost.fillAmount <= fill.fillAmount) SetBar(ghost, fill.fillAmount);
            else if (Time.time >= delayUntil) SetBar(ghost, Mathf.MoveTowards(ghost.fillAmount, fill.fillAmount, Time.deltaTime * 0.6f));
        }

        private static void SetBar(Image bar, float fraction)
        {
            if (bar == null) return;
            fraction = Mathf.Clamp01(fraction);
            bar.fillAmount = fraction;
            if (bar.sprite != null && bar.type == Image.Type.Filled) return;

            RectTransform rect = bar.rectTransform;
            if (!Mathf.Approximately(rect.anchorMax.x, fraction) || rect.anchorMin.x != 0f)
            {
                rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
                rect.anchorMax = new Vector2(fraction, rect.anchorMax.y);
                rect.offsetMin = new Vector2(0f, rect.offsetMin.y);
                rect.offsetMax = new Vector2(0f, rect.offsetMax.y);
            }
        }

        private void UpdateRoundInfo(PlayerPublicState mine, PlayerPublicState theirs)
        {
            roundText.text = game.Round > 0 ? $"ROUND {game.Round}" : "GET READY";
            if (levelText != null) levelText.text = LevelDatabase.Title(game.LevelIndex);

            float timeLeft = game.TimeLeft;
            bool timed = timeLeft > 0f && game.Phase != GamePhase.Reveal && game.Phase != GamePhase.GameOver;
            timerText.gameObject.SetActive(timed);
            timerFill.transform.parent.gameObject.SetActive(timed);

            if (timed)
            {
                float total = Mathf.Max(phaseDuration, timeLeft);
                timerText.text = Mathf.CeilToInt(timeLeft).ToString();
                timerText.color = timeLeft <= 5f ? bad : accent;

                float tick = timeLeft - Mathf.Floor(timeLeft);
                float kick = timeLeft <= 5f ? tick * tick * tick * 0.35f : 0f;
                timerText.rectTransform.localScale = Vector3.one * (1f + kick);
                timerFill.fillAmount = Mathf.Clamp01(timeLeft / total);
            }

            switch (game.Phase)
            {
                case GamePhase.Mulligan:
                    phaseText.text = mulliganSubmitted || mine.MulliganDone
                        ? "WAITING FOR OPPONENT..."
                        : "MULLIGAN  ·  CLICK CARDS YOU WANT TO REPLACE";
                    opponentStatusText.text = theirs.MulliganDone ? "READY" : "CHOOSING...";
                    break;

                case GamePhase.Declare:
                    phaseText.text = mine.Declared ? "WAITING FOR OPPONENT..." : "CHOOSE A CARD TO PLAY";
                    opponentStatusText.text = theirs.Declared ? "CARD LOCKED IN" : "THINKING...";
                    break;

                case GamePhase.TieBreak:
                    phaseText.text = mine.Declared
                        ? "WAITING FOR OPPONENT..."
                        : "TIE-BREAK  ·  PLAY ROCK, PAPER OR SCISSORS";
                    opponentStatusText.text = theirs.Declared ? "CARD LOCKED IN" : "THINKING...";
                    break;

                case GamePhase.Choose:
                    if (mine.Choosing)
                    {
                        phaseText.text = game.LocalChoice == ChoiceKind.LaserEye
                            ? "LASER EYE  ·  KNOCK A CARD OUT OF THEIR HAND"
                            : "COFFIN  ·  DIG A CARD OUT OF YOUR DISCARD PILE";
                    }
                    else
                    {
                        phaseText.text = theirs.Choosing ? "OPPONENT IS CHOOSING..." : "";
                    }
                    opponentStatusText.text = theirs.Choosing ? "CHOOSING..." : "";
                    break;

                case GamePhase.Shop:
                    phaseText.text = mine.Choosing ? "SHOP  ·  SWAP UP TO " + game.ShopMaxSwaps + " CARDS" : "WAITING FOR OPPONENT TO SHOP...";
                    opponentStatusText.text = theirs.Choosing ? "SHOPPING..." : "DONE SHOPPING";
                    break;

                case GamePhase.Reveal:
                    phaseText.text = "REVEAL";
                    opponentStatusText.text = "";
                    break;

                default:
                    phaseText.text = "";
                    opponentStatusText.text = "";
                    break;
            }

            bool opponentDone = theirs.Declared ||
                                (game.Phase == GamePhase.Mulligan && theirs.MulliganDone) ||
                                (game.Phase == GamePhase.Shop && !theirs.Choosing);
            opponentStatusText.color = opponentDone ? accent : muted;
        }

        private void RebuildMyHand()
        {
            if (game == null) return;
            IReadOnlyList<CardType> hand = game.LocalHand;

            EnsureViews(myHand, myHandRow, hand.Count, interactive: true);
            for (int i = 0; i < hand.Count; i++)
            {
                CardView view = myHand[i];
                view.Index = i;
                view.ResetVisualState();
                view.Show(hand[i], library);
            }

            selectedIndex = -1;
            if (game.Phase != GamePhase.Mulligan) mulliganSelection.Clear();
            RefreshHandInteractivity();
        }

        private void RefreshHandInteractivity()
        {
            if (game == null) return;
            GamePhase current = game.Phase;
            int me = game.LocalSlot;
            bool declared = me >= 0 && game.GetPlayer(me).Declared;

            for (int i = 0; i < myHand.Count; i++)
            {
                CardView view = myHand[i];
                if (!view.gameObject.activeSelf) continue;

                bool playable;
                switch (current)
                {
                    case GamePhase.Mulligan:
                        playable = !mulliganSubmitted;
                        break;
                    case GamePhase.Declare:
                        playable = !declared;
                        break;
                    case GamePhase.TieBreak:
                        playable = !declared && CardDatabase.IsRpsSymbol(view.Card);
                        break;
                    default:
                        playable = false;
                        break;
                }

                view.Interactable = playable;
                view.SetDimmed(current == GamePhase.TieBreak && !CardDatabase.IsRpsSymbol(view.Card));
                view.SetSelected(i == selectedIndex);
                view.SetReplaceMark(current == GamePhase.Mulligan && mulliganSelection.Contains(i));
            }
        }

        private void MarkOpponentHandDirty() => opponentHandDirty = true;

        private void UpdateOpponentHand(PlayerPublicState theirs)
        {
            IReadOnlyList<CardType> revealed = game.RevealedOpponentHand;
            int count = revealed != null ? revealed.Count : theirs.HandCount;
            if (!opponentHandDirty && count == lastOpponentHandCount) return;

            opponentHandDirty = false;
            lastOpponentHandCount = count;

            EnsureViews(opponentHand, opponentHandRow, count, interactive: false);
            for (int i = 0; i < count; i++)
            {
                CardView view = opponentHand[i];
                view.ResetVisualState();
                if (revealed != null) view.Show(revealed[i], library);
                else view.ShowBack(library);
            }

            opponentHandLabel.text = revealed != null ? "OPPONENT'S HAND  ·  REVEALED BY EYE" : "";
        }

        private void EnsureViews(List<CardView> views, RectTransform row, int count, bool interactive)
        {
            while (views.Count < count)
            {
                CardView view = Instantiate(cardPrefab, row);
                if (interactive) view.Clicked += OnHandCardClicked;
                views.Add(view);
            }

            for (int i = 0; i < views.Count; i++)
            {
                views[i].gameObject.SetActive(i < count);
                views[i].Interactable = false;
            }
        }

        private void OnHandCardClicked(CardView view)
        {
            switch (game.Phase)
            {
                case GamePhase.Mulligan:
                    if (!mulliganSelection.Remove(view.Index)) mulliganSelection.Add(view.Index);
                    GameAudio.PlaySelectCard();
                    break;

                case GamePhase.Declare:
                case GamePhase.TieBreak:
                    selectedIndex = selectedIndex == view.Index ? -1 : view.Index;
                    GameAudio.PlaySelectCard();
                    break;
            }

            RefreshHandInteractivity();
        }

        private void UpdateActionButton(PlayerPublicState mine)
        {
            bool visible = false;
            bool enabled = false;

            switch (game.Phase)
            {
                case GamePhase.Mulligan:
                    visible = !mulliganSubmitted && !mine.MulliganDone;
                    enabled = true;
                    actionLabel.text = mulliganSelection.Count == 0
                        ? "KEEP HAND"
                        : $"REPLACE {mulliganSelection.Count}";
                    break;

                case GamePhase.Declare:
                case GamePhase.TieBreak:
                    visible = !mine.Declared;
                    enabled = selectedIndex >= 0;
                    actionLabel.text = "PLAY CARD";
                    break;
            }

            actionButton.gameObject.SetActive(visible);
            actionButton.interactable = enabled;
            Color c = actionLabel.color;
            c.a = enabled ? 1f : 0.3f;
            actionLabel.color = c;
        }

        private void OnActionClicked()
        {
            switch (game.Phase)
            {
                case GamePhase.Mulligan:
                    mulliganSubmitted = true;
                    game.RequestMulligan(mulliganSelection);
                    mulliganSelection.Clear();
                    break;

                case GamePhase.Declare:
                case GamePhase.TieBreak:
                    if (selectedIndex < 0 || selectedIndex >= game.LocalHand.Count) return;
                    myPendingCard = game.LocalHand[selectedIndex];
                    game.RequestDeclare(selectedIndex);
                    selectedIndex = -1;
                    Punch(mySlotCard.transform, 0.18f, 0.25f);
                    break;
            }

            RefreshHandInteractivity();
        }

        private void OnPhaseChanged(GamePhase current)
        {
            if (current == lastPhase) return;
            GamePhase previous = lastPhase;
            lastPhase = current;

            if (previous == GamePhase.GameOver)
            {
                ResetForNewMatch();
            }

            phaseDuration = game.TimeLeft;

            if (current == GamePhase.Declare || current == GamePhase.TieBreak)
            {
                myPendingCard = CardType.None;
                selectedIndex = -1;
            }

            if (current != GamePhase.Mulligan)
            {
                mulliganSubmitted = false;
                mulliganSelection.Clear();
            }

            RefreshHandInteractivity();
        }

        private void UpdateSlots(PlayerPublicState theirs)
        {
            GamePhase current = game.Phase;
            if (current == GamePhase.Reveal || current == GamePhase.GameOver) return;

            bool choosing = current == GamePhase.Declare || current == GamePhase.TieBreak || current == GamePhase.Choose;
            if (choosing)
            {
                ShowSlot(mySlotCard, mySlotLabel, myPendingCard, false, myPendingCard == CardType.None ? "YOUR CARD" : "LOCKED IN");
                ShowSlot(opponentSlotCard, opponentSlotLabel, CardType.None, theirs.Declared, theirs.Declared ? "LOCKED IN" : OpponentName);
            }
            else
            {
                ShowSlot(mySlotCard, mySlotLabel, CardType.None, false, "YOUR CARD");
                ShowSlot(opponentSlotCard, opponentSlotLabel, CardType.None, false, OpponentName);
            }
        }

        private readonly Dictionary<CardView, (CardType, bool, string)> slotCache = new Dictionary<CardView, (CardType, bool, string)>();

        private void ShowSlot(CardView view, TextMeshProUGUI label, CardType card, bool faceDown, string caption)
        {
            var key = (card, faceDown, caption);
            if (slotCache.TryGetValue(view, out var previous) && previous.Equals(key)) return;
            slotCache[view] = key;

            view.ResetVisualState();
            if (card != CardType.None)
            {
                view.gameObject.SetActive(true);
                view.Show(card, library);
            }
            else if (faceDown)
            {
                view.gameObject.SetActive(true);
                view.ShowBack(library);
            }
            else
            {
                view.gameObject.SetActive(false);
            }

            label.text = caption;
        }

        private void ShowClash(ClashResult clash)
        {
            int me = game.LocalSlot;
            if (me < 0) return;
            int opponent = 1 - me;

            CardType myCard = clash.ActiveCardOf(me);
            CardType theirCard = clash.ActiveCardOf(opponent);
            bool myDug = clash.DugOf(me) != CardType.None;
            bool theirDug = clash.DugOf(opponent) != CardType.None;

            ShowSlot(mySlotCard, mySlotLabel, clash.CardOf(me), false, MyName);
            ShowSlot(opponentSlotCard, opponentSlotLabel, CardType.None, clash.CardOf(opponent) != CardType.None, OpponentName);
            mySlotCard.SetDimmed(false);
            opponentSlotCard.SetDimmed(false);

            string title;
            string subtitle;
            Color color;

            if (clash.Winner == me)
            {
                title = "YOU WIN THE CLASH";
                subtitle = $"OPPONENT LOSES {clash.Damage} HP";
                color = good;
            }
            else if (clash.Winner == opponent)
            {
                title = "YOU LOSE THE CLASH";
                subtitle = $"YOU LOSE {clash.Damage} HP";
                color = bad;
            }
            else if (clash.Tie)
            {
                title = "TIE!";
                subtitle = "DAMAGE STACKS  ·  TIE-BREAK WITH ROCK, PAPER OR SCISSORS";
                color = accent;
            }
            else
            {
                title = "NO DAMAGE";
                subtitle = "";
                color = muted;
            }

            if (myDug) subtitle = Join(subtitle, $"YOUR COFFIN DUG UP {NameOf(myCard)}");
            if (theirDug) subtitle = Join(subtitle, $"THEIR COFFIN DUG UP {NameOf(theirCard)}");
            if (clash.LaserTakenBy(me) != CardType.None)
                subtitle = Join(subtitle, $"YOUR LASER EYE KNOCKED THEIR {NameOf(clash.LaserTakenBy(me))} TO THE DISCARD PILE");
            if (clash.LaserTakenBy(opponent) != CardType.None)
                subtitle = Join(subtitle, $"THEIR LASER EYE KNOCKED YOUR {NameOf(clash.LaserTakenBy(opponent))} TO THE DISCARD PILE");
            if (clash.BurnedOf(opponent)) subtitle = Join(subtitle, $"YOUR MATCH BURNED THEIR {NameOf(theirCard)}");
            if (clash.BurnedOf(me)) subtitle = Join(subtitle, $"THEIR MATCH BURNED YOUR {NameOf(myCard)}");
            if (!clash.BurnedOf(me) && (myCard == CardType.Eye || myCard == CardType.LaserEye))
                subtitle = Join(subtitle, "YOU SEE THEIR HAND");
            if (!clash.BurnedOf(me) && (myCard == CardType.Shuffle || myCard == CardType.ShuffleAndDraw))
                subtitle = Join(subtitle, "DISCARD SHUFFLED INTO YOUR DECK");

            resultTitle.text = title;
            resultTitle.color = color;
            resultSubtitle.text = subtitle;
            resultGroup.alpha = 0f;

            if (anyHand == null) anyHand = FindAnyObjectByType<HandPuppet>();
            bool hands = anyHand != null;
            float revealDelay = hands ? anyHand.ThrowDuration : impactDelayWithoutHands;
            float delay = revealDelay + (hands ? 0.06f : 0f);
            hpHoldUntil = Time.time + delay;
            if (clashRoutine != null) StopCoroutine(clashRoutine);
            clashRoutine = StartCoroutine(LandClash(clash, me, revealDelay, delay - revealDelay,
                SlotCaption(myCard, clash.BurnedOf(me), myDug, MyName),
                SlotCaption(theirCard, clash.BurnedOf(opponent), theirDug, OpponentName)));
        }

        private IEnumerator LandClash(ClashResult clash, int me, float revealDelay, float impactDelay,
            string myCaption, string theirCaption)
        {
            yield return new WaitForSeconds(revealDelay);

            int other = 1 - me;
            ShowSlot(mySlotCard, mySlotLabel, clash.ActiveCardOf(me), false, myCaption);
            ShowSlot(opponentSlotCard, opponentSlotLabel, clash.ActiveCardOf(other), false, theirCaption);
            mySlotCard.SetDimmed(clash.BurnedOf(me));
            opponentSlotCard.SetDimmed(clash.BurnedOf(other));
            Punch(opponentSlotCard.transform, 0.22f, 0.3f);

            if (impactDelay > 0f) yield return new WaitForSeconds(impactDelay);

            resultGroup.alpha = 1f;
            resultShownAt = Time.time;
            Punch(resultTitle.transform, 0.6f, 0.45f);

            int opponent = 1 - me;
            float power = Mathf.Clamp(clash.Damage / 5f, 0.6f, 2.5f);
            if (clash.Winner == me || clash.Winner == opponent)
            {
                bool iWon = clash.Winner == me;
                if (clash.Damage > 0) GameAudio.PlayHit();
                Punch((iWon ? mySlotCard : opponentSlotCard).transform, 0.3f, 0.35f);
                Shake((iWon ? opponentSlotCard : mySlotCard).transform, 14f * power, 0.45f);

                Shake(PanelOf(iWon ? opponentHpFill : myHpFill), 9f * power, 0.4f);
                if (iWon) opponentGhostDelayUntil = Time.time + 0.45f;
                else myGhostDelayUntil = Time.time + 0.45f;

                if (!iWon && screenFlash != null) StartCoroutine(FlashScreen(0.45f * Mathf.Clamp(power, 0.8f, 1.6f)));
            }
            else if (clash.Tie)
            {
                Shake(mySlotCard.transform, 6f, 0.3f);
                Shake(opponentSlotCard.transform, 6f, 0.3f);
            }

            clashRoutine = null;
        }

        private IEnumerator FlashScreen(float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / duration;
                screenFlash.color = new Color(hitFlashColor.r, hitFlashColor.g, hitFlashColor.b, hitFlashColor.a * k * k);
                yield return null;
            }
            screenFlash.color = Clear(hitFlashColor);
        }

        private static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);

        private void Punch(Transform target, float amount, float duration)
        {
            if (target == null) return;
            StartTween(target, PunchRoutine(target, amount, duration));
        }

        private void Shake(Transform target, float strength, float duration)
        {
            if (target == null) return;
            StartTween(target, ShakeRoutine(target, strength, duration));
        }

        private void StartTween(Transform target, IEnumerator routine)
        {
            if (tweens.TryGetValue(target, out Coroutine running) && running != null)
            {
                StopCoroutine(running);
                RestoreTween(target);
            }
            tweenRest[target] = (target.localPosition, target.localScale, target.localRotation);
            tweens[target] = StartCoroutine(routine);
        }

        private void RestoreTween(Transform target)
        {
            if (!tweenRest.TryGetValue(target, out var rest)) return;
            target.localPosition = rest.position;
            target.localScale = rest.scale;
            target.localRotation = rest.rotation;
        }

        private IEnumerator PunchRoutine(Transform target, float amount, float duration)
        {
            Vector3 baseScale = tweenRest[target].scale;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;

                float s;
                if (k < 0.15f) s = amount * (k / 0.15f);
                else
                {
                    float u = (k - 0.15f) / 0.85f;
                    s = amount * Mathf.Cos(u * Mathf.PI * 2.5f) * (1f - u) * (1f - u);
                }
                target.localScale = baseScale * (1f + s);
                yield return null;
            }
            RestoreTween(target);
            tweens[target] = null;
        }

        private IEnumerator ShakeRoutine(Transform target, float strength, float duration)
        {
            Vector3 basePosition = tweenRest[target].position;
            Quaternion baseRotation = tweenRest[target].rotation;
            float seed = Random.value * 10f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / duration;
                float x = Mathf.Sin((t + seed) * 55f) * k * k;
                float y = Mathf.Cos((t + seed) * 47f) * k * k;
                target.localRotation = baseRotation * Quaternion.Euler(0f, 0f, x * strength * 0.35f);
                target.localPosition = basePosition + new Vector3(x * strength, y * strength * 0.4f, 0f);
                yield return null;
            }
            RestoreTween(target);
            tweens[target] = null;
        }

        private static string SlotCaption(CardType card, bool burned, bool dug, string owner)
        {
            if (card == CardType.None) return "NO CARD";
            if (burned) return "BURNED";
            return dug ? owner + "  ·  FROM COFFIN" : owner;
        }

        private static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : a + "\n" + b;

        private static string NameOf(CardType card) =>
            card == CardType.None ? "CARD" : CardDatabase.Get(card).Name.ToUpperInvariant();

        private void UpdatePicker()
        {
            if (picker == null) return;

            if (game.Phase == GamePhase.Shop && game.ShopOffer != null && game.ShopDeck != null)
            {
                int key = game.ShopVersion * 2;
                if (picker.OpenedKey != key)
                {
                    picker.OpenShop(key, game.ShopOffer, game.ShopDeck, game.ShopMaxSwaps, game.RequestShopSwap);
                }
            }
            else if (game.Phase == GamePhase.Choose && game.LocalChoice != ChoiceKind.None && game.ChoiceOptions != null)
            {
                int key = game.ChoiceVersion * 2 + 1;
                if (picker.OpenedKey != key)
                {
                    if (game.LocalChoice == ChoiceKind.Coffin)
                    {
                        picker.OpenPick(key, "COFFIN", "DIG A CARD OUT OF YOUR DISCARD PILE  ·  IT IS PLAYED INSTEAD OF THE COFFIN",
                            "YOUR DISCARD PILE", game.ChoiceOptions, card => card != CardType.Coffin, game.RequestChoice);
                    }
                    else
                    {
                        picker.OpenPick(key, "LASER EYE", "PICK A CARD FROM YOUR OPPONENT'S HAND  ·  IT GOES TO THEIR DISCARD PILE",
                            "OPPONENT'S HAND", game.ChoiceOptions, null, game.RequestChoice);
                    }
                }
            }
            else if (picker.IsOpen)
            {
                picker.Close();
            }

            if (picker.IsOpen) picker.SetTimeLeft(game.TimeLeft);
        }

        private void UpdateGameOver(int me, PlayerPublicState mine, PlayerPublicState theirs)
        {
            if (game.Phase != GamePhase.GameOver) return;

            if (gameOverOverlay.alpha <= 0f)
            {
                if (game.Winner == GameManager.WinnerDraw)
                {
                    ShowGameOver("DRAW", "YOU KNOCKED EACH OTHER OUT", accent, withSummary: true);
                }
                else if (game.Winner == me)
                {
                    bool forfeit = theirs.Left || theirs.Hp > 0;
                    ShowGameOver("VICTORY", forfeit ? "YOUR OPPONENT LEFT THE TABLE" : "THE HOUSE TIPS ITS HAT", good, withSummary: true);
                    GameAudio.PlayWin();
                }
                else
                {
                    ShowGameOver("DEFEAT", "BETTER LUCK NEXT HAND", bad, withSummary: true);
                    GameAudio.PlayDefeat();
                }

                nextSummaryUpdate = 0f;
                RecordMatch(me);
            }

            if (!summaryUiReady || Time.unscaledTime < nextSummaryUpdate) return;
            nextSummaryUpdate = Time.unscaledTime + 0.1f;

            UpdateSummary(me, mine, theirs);
            UpdateVotes(mine, theirs);
        }

        private void RecordMatch(int me)
        {
            string opponentName = OpponentName;
            if (GameManager.BotOpponent || opponentName == GameManager.BotName) return;

            int outcome = game.Winner == GameManager.WinnerDraw ? 0 : game.Winner == me ? 1 : -1;
            MatchRecords.RecordMatch(MyName, opponentName, outcome, game.Stats.Of(me));
        }

        private void UpdateSummary(int me, PlayerPublicState mine, PlayerPublicState theirs)
        {
            MatchStats stats = game.Stats;
            PlayerMatchStats a = stats.Of(me);
            PlayerMatchStats b = stats.Of(1 - me);

            summaryInfoText.text =
                $"{LevelDatabase.Title(game.LevelIndex)}   ·   MATCH {stats.MatchNumber}   ·   SERIES {a.SeriesWins} - {b.SeriesWins}";
            statsMineHeader.text = game.GetPlayerName(me);
            statsTheirsHeader.text = game.GetPlayerName(1 - me);

            int[] myValues = { mine.Hp, a.ClashesWon, a.DamageDealt, a.BiggestHit, a.CardsPlayed, a.Burns };
            int[] theirValues = { theirs.Hp, b.ClashesWon, b.DamageDealt, b.BiggestHit, b.CardsPlayed, b.Burns };
            int rows = Mathf.Min(statMine.Length, statTheirs.Length, myValues.Length);
            for (int i = 0; i < rows; i++)
            {
                statMine[i].text = myValues[i].ToString();
                statTheirs[i].text = theirValues[i].ToString();
                statMine[i].color = myValues[i] > theirValues[i] ? accent : Color.white;
                statTheirs[i].color = theirValues[i] > myValues[i] ? accent : Color.white;
            }

            int seconds = Mathf.RoundToInt(stats.DurationSeconds);
            statsFooter.text = $"ROUNDS {game.Round}   ·   TIES {stats.Ties}   ·   TIME {seconds / 60}:{seconds % 60:00}";
        }

        private void UpdateVotes(PlayerPublicState mine, PlayerPublicState theirs)
        {
            if (connectionLost) return;

            bool opponentHere = !theirs.Left;
            bool canLobby = game.CanReturnToLobby;
            string nextLevel = LevelDatabase.Get(LevelDatabase.Next(game.LevelIndex)).Name;
            SetButtonLabel(nextLevelButton, $"NEXT LEVEL\n<size=55%>{nextLevel}</size>");
            SetVoteButtons(mine.Vote, opponentHere ? theirs.Vote : PostMatchChoice.None, opponentHere, canLobby);

            PostMatchChoice agreed = game.AgreedChoice;
            if (agreed != PostMatchChoice.None)
            {
                int seconds = Mathf.Max(1, Mathf.CeilToInt(game.TimeLeft));
                SetVoteStatus($"{ChoiceName(agreed)} IN {seconds}...", accent);
            }
            else if (!opponentHere)
            {
                SetVoteStatus(canLobby && game.IsServer
                    ? "YOUR OPPONENT LEFT  ·  GO BACK TO THE LOBBY TO WAIT FOR SOMEONE NEW"
                    : "YOUR OPPONENT LEFT THE TABLE", bad);
            }
            else if (theirs.Vote != PostMatchChoice.None && theirs.Vote != mine.Vote)
            {
                SetVoteStatus($"OPPONENT VOTED: {ChoiceName(theirs.Vote)}", accent);
            }
            else if (mine.Vote != PostMatchChoice.None)
            {
                SetVoteStatus("WAITING FOR YOUR OPPONENT'S VOTE...", muted);
            }
            else
            {
                SetVoteStatus("VOTE  ·  BOTH PLAYERS HAVE TO PICK THE SAME OPTION", muted);
            }
        }

        private void SetVoteButtons(PostMatchChoice myVote, PostMatchChoice theirVote, bool canPlayOn, bool canLobby)
        {
            StyleVoteButton(rematchButton, PostMatchChoice.Rematch, myVote, theirVote, canPlayOn);
            StyleVoteButton(nextLevelButton, PostMatchChoice.NextLevel, myVote, theirVote, canPlayOn);
            lobbyButton.gameObject.SetActive(game == null || game.CanReturnToLobby);
            StyleVoteButton(lobbyButton, PostMatchChoice.Lobby, myVote, theirVote, canLobby);
        }

        private void StyleVoteButton(Button button, PostMatchChoice choice, PostMatchChoice myVote, PostMatchChoice theirVote, bool interactable)
        {
            button.interactable = interactable;

            (Color image, ColorBlock colors) look = voteButtonLooks[button];
            bool picked = myVote == choice;
            if (button.targetGraphic != null) button.targetGraphic.color = picked ? accent : look.image;
            if (picked)
            {
                ColorBlock colors = look.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
                colors.selectedColor = Color.white;
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                button.colors = colors;
            }
            else
            {
                button.colors = look.colors;
            }

            foreach (TextMeshProUGUI label in button.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.name == "Badge")
                {
                    label.gameObject.SetActive(theirVote == choice);
                    continue;
                }

                Color c = label.color;
                c.a = interactable ? 1f : 0.3f;
                label.color = c;
            }
        }

        private void OnVoteClicked(PostMatchChoice choice)
        {
            if (connectionLost || game == null || !game.IsSpawned || game.Phase != GamePhase.GameOver) return;
            game.RequestVote(choice);
            nextSummaryUpdate = 0f;
        }

        private void SetVoteStatus(string text, Color color)
        {
            voteStatusText.text = text;
            voteStatusText.color = color;
        }

        private string ChoiceName(PostMatchChoice choice)
        {
            switch (choice)
            {
                case PostMatchChoice.Rematch:
                    return "REMATCH";
                case PostMatchChoice.NextLevel:
                    return "NEXT LEVEL (" + LevelDatabase.Get(LevelDatabase.Next(game.LevelIndex)).Name + ")";
                case PostMatchChoice.Lobby:
                    return "BACK TO LOBBY";
                default:
                    return "";
            }
        }

        private static void SetButtonLabel(Button button, string text)
        {
            foreach (TextMeshProUGUI label in button.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.name == "Badge") continue;
                label.text = text;
                return;
            }
        }

        private void ShowGameOver(string title, string subtitle, Color color, bool withSummary)
        {
            gameOverTitle.text = title;
            gameOverTitle.color = color;
            gameOverSubtitle.text = subtitle;
            if (summaryUiReady)
            {
                summaryGroup.SetActive(withSummary);
                voteGroup.SetActive(withSummary);
                gameOverPanel.sizeDelta = withSummary ? summaryPanelSize : compactPanelSize;
            }
            SetGroup(gameOverOverlay, true);
            SetGroup(waitingOverlay, false);
            actionButton.gameObject.SetActive(false);
        }

        private void ResetForNewMatch()
        {
            SetGroup(gameOverOverlay, false);
            resultGroup.alpha = 0f;
            displayedMyHp = -1f;
            displayedOpponentHp = -1f;
            lastOpponentHandCount = -1;
            opponentHandDirty = true;
            myPendingCard = CardType.None;
            selectedIndex = -1;
            mulliganSubmitted = false;
            mulliganSelection.Clear();
            slotCache.Clear();
            mySlotCard.SetDimmed(false);
            opponentSlotCard.SetDimmed(false);
            ShowSlot(mySlotCard, mySlotLabel, CardType.None, false, "YOUR CARD");
            ShowSlot(opponentSlotCard, opponentSlotLabel, CardType.None, false, OpponentName);
        }

        private static void SetGroup(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }
    }
}
