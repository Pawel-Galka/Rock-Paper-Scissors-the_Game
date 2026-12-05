using System;
using System.Collections;
using System.Collections.Generic;
using TheRPS.Cards;
using TheRPS.Networking;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheRPS.Gameplay
{
    public class GameManager : NetworkBehaviour
    {
        public const sbyte WinnerUndecided = -2;
        public const sbyte WinnerDraw = -1;

        public static bool BotOpponent;

        public static GameManager Instance { get; private set; }

        public const string BotName = "HOUSE BOT";

        [Header("Rules")]
        [SerializeField] private float mulliganSeconds = 20f;
        [SerializeField] private float revealSeconds = 3.5f;
        [Tooltip("Time to pick a card for a Coffin or a Laser Eye.")]
        [SerializeField] private float chooseSeconds = 15f;
        [SerializeField] private List<CardType> startingDeck = new List<CardType>
        {
            CardType.Rock, CardType.Rock, CardType.Rock,
            CardType.Paper, CardType.Paper, CardType.Paper,
            CardType.Scissors, CardType.Scissors, CardType.Scissors,
            CardType.Pistol, CardType.Shuffle, CardType.Eye, CardType.Match,
        };

        [Header("Shop")]
        [Tooltip("The shop opens after every N-th round.")]
        [SerializeField] private int shopEveryRounds = 3;
        [SerializeField] private float shopSeconds = 30f;
        [Tooltip("How many cards each player is offered.")]
        [SerializeField] private int shopOfferSize = 5;
        [Tooltip("How many of their own cards a player may swap per visit.")]
        [SerializeField] private int shopMaxSwaps = 3;
        [Tooltip("Cards the shop can offer (each offer is drawn from this list without repeats).")]
        [SerializeField] private List<CardType> shopPool = new List<CardType>
        {
            CardType.Pistol, CardType.Shuffle, CardType.Eye, CardType.Match, CardType.Coffin,
            CardType.BiggerRock, CardType.HarderPaper, CardType.SharperScissors,
            CardType.DoubleBarreledPistol, CardType.ShuffleAndDraw, CardType.LaserEye,
        };

        public int ShopMaxSwaps => shopMaxSwaps;

        private readonly NetworkVariable<GamePhase> phase = new NetworkVariable<GamePhase>(GamePhase.WaitingForPlayers);
        private readonly NetworkVariable<int> round = new NetworkVariable<int>();
        private readonly NetworkVariable<double> phaseEndsAt = new NetworkVariable<double>();
        private readonly NetworkVariable<PlayerPublicState> player0 = new NetworkVariable<PlayerPublicState>();
        private readonly NetworkVariable<PlayerPublicState> player1 = new NetworkVariable<PlayerPublicState>();
        private readonly NetworkVariable<ClashResult> lastClash = new NetworkVariable<ClashResult>();
        private readonly NetworkVariable<sbyte> winner = new NetworkVariable<sbyte>(WinnerUndecided);
        private readonly NetworkVariable<byte> level = new NetworkVariable<byte>();
        private readonly NetworkVariable<MatchStats> stats = new NetworkVariable<MatchStats>();
        private readonly NetworkVariable<PostMatchChoice> agreedChoice = new NetworkVariable<PostMatchChoice>();
        private readonly NetworkVariable<bool> lobbyAvailable = new NetworkVariable<bool>();
        private readonly NetworkVariable<FixedString32Bytes> name0 = new NetworkVariable<FixedString32Bytes>();
        private readonly NetworkVariable<FixedString32Bytes> name1 = new NetworkVariable<FixedString32Bytes>();

        [Header("After the match")]
        [Tooltip("Seconds between both players agreeing on a vote and it happening.")]
        [SerializeField] private float voteCountdownSeconds = 3f;
        [SerializeField] private float botVoteDelay = 1f;

        public GamePhase Phase => phase.Value;
        public int Round => round.Value;
        public sbyte Winner => winner.Value;
        public PlayerPublicState GetPlayer(int slot) => slot == 0 ? player0.Value : player1.Value;

        public int LevelIndex => level.Value;
        public LevelDefinition Level => LevelDatabase.Get(level.Value);

        public MatchStats Stats => stats.Value;

        public PostMatchChoice AgreedChoice => agreedChoice.Value;

        public bool CanReturnToLobby => lobbyAvailable.Value;

        public string GetPlayerName(int slot)
        {
            string value = (slot == 0 ? name0 : name1).Value.ToString();
            return string.IsNullOrWhiteSpace(value) ? (slot == LocalSlot ? "YOU" : "OPPONENT") : value;
        }

        public float TimeLeft
        {
            get
            {
                if (!IsSpawned || phaseEndsAt.Value <= 0) return 0f;
                return Mathf.Max(0f, (float)(phaseEndsAt.Value - NetworkManager.ServerTime.Time));
            }
        }

        public int LocalSlot
        {
            get
            {
                if (!IsSpawned) return -1;
                ulong local = NetworkManager.LocalClientId;
                if (player0.Value.Assigned && player0.Value.ClientId == local) return 0;
                if (player1.Value.Assigned && player1.Value.ClientId == local) return 1;
                return -1;
            }
        }

        private readonly List<CardType> localHand = new List<CardType>();
        private CardType[] revealedOpponentHand;
        private int revealedOnRound;

        public IReadOnlyList<CardType> LocalHand => localHand;

        public IReadOnlyList<CardType> RevealedOpponentHand => revealedOpponentHand;

        private ChoiceKind localChoice;
        private CardType[] choiceOptions;
        private CardType[] shopOffer;
        private CardType[] shopDeck;

        public ChoiceKind LocalChoice => localChoice;

        public IReadOnlyList<CardType> ChoiceOptions => choiceOptions;

        public int ChoiceVersion { get; private set; }

        public IReadOnlyList<CardType> ShopOffer => shopOffer;

        public IReadOnlyList<CardType> ShopDeck => shopDeck;
        public int ShopVersion { get; private set; }

        public event Action HandChanged;
        public event Action OpponentHandRevealed;
        public event Action<ClashResult> ClashResolved;
        public event Action<GamePhase> PhaseChanged;

        private class Seat
        {
            public ulong ClientId;
            public bool IsBot;
            public bool Ready;
            public PlayerDeck Deck;
            public int Hp;
            public int Pot;
            public CardType Pending;
            public bool Declared;
            public bool MulliganDone;
            public PostMatchChoice Vote;
            public bool Left;

            public bool Choosing;
            public ChoiceKind Choice;
            public CardType[] ChoiceOptions;
            public int ChoiceIndex = -1;
            public CardType[] ShopOffer;

            public int[] ShopDeckMap;
            public CardType[] ShopDeckSorted;
        }

        private readonly Seat[] seats = { new Seat(), new Seat() };
        private readonly PlayerMatchStats[] playerStats = new PlayerMatchStats[2];
        private int ties;
        private int matchNumber;
        private double matchStartedAt;
        private float matchDuration;
        private System.Random random;
        private Coroutine gameLoop;
        private Coroutine voteCountdown;
        private Coroutine botVote;
        private bool leavingScene;
        private bool lastClashTied;

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            phase.OnValueChanged += HandlePhaseChanged;
            lastClash.OnValueChanged += HandleClashChanged;

            if (IsServer)
            {
                random = new System.Random();
                NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;

                level.Value = (byte)LevelDatabase.Wrap(MatchSettings.LevelIndex);
                lobbyAvailable.Value = !BotOpponent;

                if (BotOpponent)
                {
                    seats[1].IsBot = true;
                    seats[1].Ready = true;
                    seats[1].ClientId = ulong.MaxValue;
                    name1.Value = new FixedString32Bytes(BotName);
                }
            }

            if (IsClient)
            {
                ReadyRpc(ToFixedName(PlayerProfile.Nickname));
            }
        }

        public override void OnNetworkDespawn()
        {
            phase.OnValueChanged -= HandlePhaseChanged;
            lastClash.OnValueChanged -= HandleClashChanged;

            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            }

            StopServerCoroutines();
        }

        private void StopServerCoroutines()
        {
            StopAllCoroutines();
            gameLoop = null;
            voteCountdown = null;
            botVote = null;
        }

        private bool StillRunning()
        {
            if (IsSpawned && NetworkManager != null && NetworkManager.IsListening) return true;
            StopServerCoroutines();
            return false;
        }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        private void HandlePhaseChanged(GamePhase previous, GamePhase current)
        {
            if (previous == GamePhase.GameOver && current != GamePhase.GameOver && revealedOpponentHand != null)
            {
                revealedOpponentHand = null;
                OpponentHandRevealed?.Invoke();
            }

            if (current == GamePhase.Reveal && revealedOpponentHand != null && round.Value > revealedOnRound)
            {
                revealedOpponentHand = null;
                OpponentHandRevealed?.Invoke();
            }

            if (current != GamePhase.Choose) localChoice = ChoiceKind.None;
            if (current != GamePhase.Shop) shopOffer = shopDeck = null;

            PhaseChanged?.Invoke(current);
        }

        private void HandleClashChanged(ClashResult previous, ClashResult current)
        {
            if (current.Sequence != previous.Sequence)
            {
                ClashResolved?.Invoke(current);
            }
        }

        public void RequestMulligan(IReadOnlyCollection<int> handIndices)
        {
            var indices = new int[handIndices.Count];
            int i = 0;
            foreach (int index in handIndices) indices[i++] = index;
            SubmitMulliganRpc(indices);
        }

        public void RequestDeclare(int handIndex)
        {
            DeclareCardRpc(handIndex);
        }

        public void RequestVote(PostMatchChoice choice)
        {
            VoteRpc(choice);
        }

        public void RequestChoice(int optionIndex)
        {
            localChoice = ChoiceKind.None;
            SubmitChoiceRpc(optionIndex);
        }

        public void RequestShopSwap(int[] deckIndices, int[] offerIndices)
        {
            shopOffer = shopDeck = null;
            SubmitShopRpc(deckIndices, offerIndices);
        }

        [Rpc(SendTo.Server)]
        private void SubmitChoiceRpc(int optionIndex, RpcParams rpcParams = default)
        {
            int slot = SlotOf(rpcParams.Receive.SenderClientId);
            if (slot < 0) return;
            TrySubmitChoice(slot, optionIndex);
        }

        [Rpc(SendTo.Server)]
        private void SubmitShopRpc(int[] deckIndices, int[] offerIndices, RpcParams rpcParams = default)
        {
            int slot = SlotOf(rpcParams.Receive.SenderClientId);
            if (slot < 0) return;
            if (!TryShop(slot, deckIndices, offerIndices))
            {
                TryShop(slot, Array.Empty<int>(), Array.Empty<int>());
            }
        }

        [Rpc(SendTo.Server)]
        private void ReadyRpc(FixedString32Bytes playerName, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;

            foreach (Seat seat in seats)
            {
                if (seat.Ready && !seat.IsBot && seat.ClientId == sender) return;
            }

            Seat free = !seats[0].Ready ? seats[0] : !seats[1].Ready ? seats[1] : null;
            if (free == null)
            {
                Debug.LogWarning($"[Game] Client {sender} joined but both seats are taken.");
                return;
            }

            free.ClientId = sender;
            free.Ready = true;
            if (free == seats[0]) name0.Value = playerName;
            else name1.Value = playerName;
            SyncPublicState();

            if (seats[0].Ready && seats[1].Ready && gameLoop == null)
            {
                gameLoop = StartCoroutine(GameLoop());
            }
        }

        [Rpc(SendTo.Server)]
        private void SubmitMulliganRpc(int[] handIndices, RpcParams rpcParams = default)
        {
            int slot = SlotOf(rpcParams.Receive.SenderClientId);
            if (slot < 0 || phase.Value != GamePhase.Mulligan) return;

            Seat seat = seats[slot];
            if (seat.MulliganDone) return;

            seat.Deck.Mulligan(handIndices);
            seat.MulliganDone = true;
            SendHand(slot);
            SyncPublicState();
        }

        [Rpc(SendTo.Server)]
        private void DeclareCardRpc(int handIndex, RpcParams rpcParams = default)
        {
            int slot = SlotOf(rpcParams.Receive.SenderClientId);
            if (slot < 0) return;
            TryDeclare(slot, handIndex);
        }

        [Rpc(SendTo.Server)]
        private void VoteRpc(PostMatchChoice choice, RpcParams rpcParams = default)
        {
            int slot = SlotOf(rpcParams.Receive.SenderClientId);
            if (slot < 0 || phase.Value != GamePhase.GameOver || leavingScene) return;
            if (choice == PostMatchChoice.Lobby && !lobbyAvailable.Value) return;

            Seat seat = seats[slot];
            seat.Vote = seat.Vote == choice ? PostMatchChoice.None : choice;

            int otherSlot = 1 - slot;
            if (seats[otherSlot].IsBot)
            {
                if (botVote != null) StopCoroutine(botVote);
                botVote = null;
                if (seat.Vote == PostMatchChoice.None) seats[otherSlot].Vote = PostMatchChoice.None;
                else botVote = StartCoroutine(BotVote(otherSlot, seat.Vote));
            }

            SyncPublicState();
            EvaluateVotes();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void HandRpc(byte[] cards, RpcParams rpcParams = default)
        {
            localHand.Clear();
            foreach (byte card in cards) localHand.Add((CardType)card);
            HandChanged?.Invoke();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void RevealOpponentHandRpc(byte[] cards, RpcParams rpcParams = default)
        {
            revealedOnRound = round.Value;
            revealedOpponentHand = new CardType[cards.Length];
            for (int i = 0; i < cards.Length; i++) revealedOpponentHand[i] = (CardType)cards[i];
            OpponentHandRevealed?.Invoke();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ChoiceRpc(byte kind, byte[] options, RpcParams rpcParams = default)
        {
            localChoice = (ChoiceKind)kind;
            choiceOptions = FromBytes(options);
            ChoiceVersion++;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ShopRpc(byte[] offer, byte[] deck, RpcParams rpcParams = default)
        {
            shopOffer = FromBytes(offer);
            shopDeck = FromBytes(deck);
            ShopVersion++;
        }

        private void SendHand(int slot)
        {
            Seat seat = seats[slot];
            if (seat.IsBot) return;
            HandRpc(ToBytes(seat.Deck.Hand), RpcTarget.Single(seat.ClientId, RpcTargetUse.Temp));
        }

        private void SendOpponentHand(int viewerSlot)
        {
            Seat viewer = seats[viewerSlot];
            if (viewer.IsBot) return;
            Seat opponent = seats[1 - viewerSlot];
            RevealOpponentHandRpc(ToBytes(opponent.Deck.Hand), RpcTarget.Single(viewer.ClientId, RpcTargetUse.Temp));
        }

        private IEnumerator GameLoop()
        {
            LevelDefinition rules = Level;

            for (int slot = 0; slot < 2; slot++)
            {
                Seat seat = seats[slot];
                seat.Deck = new PlayerDeck(startingDeck, random);
                seat.Hp = rules.StartingHp;
                seat.Pot = 0;
                seat.Pending = CardType.None;
                seat.Declared = false;
                seat.Vote = PostMatchChoice.None;
                seat.Deck.Draw(rules.HandSize);
                SendHand(slot);
            }

            round.Value = 0;
            winner.Value = WinnerUndecided;
            agreedChoice.Value = PostMatchChoice.None;
            ResetMatchStats();
            SyncPublicState();

            foreach (Seat seat in seats) seat.MulliganDone = seat.IsBot;
            SetPhase(GamePhase.Mulligan, mulliganSeconds);
            SyncPublicState();
            yield return WaitForPhase(() => seats[0].MulliganDone && seats[1].MulliganDone);

            while (winner.Value == WinnerUndecided)
            {
                round.Value++;
                for (int slot = 0; slot < 2; slot++)
                {
                    PlayerDeck deck = seats[slot].Deck;
                    while (deck.HandCount < rules.HandSize && deck.Draw()) { }
                    SendHand(slot);
                }
                SyncPublicState();

                yield return DeclarePhase(tieBreak: false);
                yield return ResolveClash(tieBreak: false);
                bool tie = lastClashTied;
                yield return RevealPhase();

                while (tie && winner.Value == WinnerUndecided)
                {
                    for (int slot = 0; slot < 2; slot++)
                    {
                        if (seats[slot].Deck.HandCount > 0 || !seats[slot].Deck.Draw()) continue;
                        SendHand(slot);
                    }
                    SyncPublicState();

                    bool anyoneCanAnswer = CanPlayInTieBreak(0) || CanPlayInTieBreak(1);
                    if (!anyoneCanAnswer)
                    {
                        seats[0].Pot = seats[1].Pot = 0;
                        SyncPublicState();
                        break;
                    }

                    yield return DeclarePhase(tieBreak: true);
                    yield return ResolveClash(tieBreak: true);
                    tie = lastClashTied;
                    yield return RevealPhase();
                }

                if (winner.Value == WinnerUndecided && shopEveryRounds > 0 && round.Value % shopEveryRounds == 0)
                {
                    yield return ShopPhase();
                }
            }

            gameLoop = null;
            FinishMatch();
        }

        private IEnumerator DeclarePhase(bool tieBreak)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                Seat seat = seats[slot];
                seat.Pending = CardType.None;

                seat.Declared = tieBreak ? !CanPlayInTieBreak(slot) : seat.Deck.HandCount == 0;
            }

            SyncPublicState();
            SetPhase(tieBreak ? GamePhase.TieBreak : GamePhase.Declare, Level.DeclareSeconds);

            for (int slot = 0; slot < 2; slot++)
            {
                if (seats[slot].IsBot && !seats[slot].Declared)
                {
                    StartCoroutine(BotDeclare(slot, tieBreak));
                }
            }

            yield return WaitForPhase(() => seats[0].Declared && seats[1].Declared);
        }

        private IEnumerator RevealPhase()
        {
            yield return WaitForPhase(() => false);
        }

        private IEnumerator WaitForPhase(Func<bool> done)
        {
            while (!done() && NetworkManager.ServerTime.Time < phaseEndsAt.Value)
            {
                yield return null;
                if (!StillRunning()) yield break;
            }
        }

        private void SetPhase(GamePhase newPhase, float seconds)
        {
            phaseEndsAt.Value = seconds > 0f ? NetworkManager.ServerTime.Time + seconds : 0;
            phase.Value = newPhase;
        }

        private bool TryDeclare(int slot, int handIndex)
        {
            GamePhase current = phase.Value;
            if (current != GamePhase.Declare && current != GamePhase.TieBreak) return false;

            Seat seat = seats[slot];
            if (seat.Declared || handIndex < 0 || handIndex >= seat.Deck.HandCount) return false;

            CardType card = seat.Deck.Hand[handIndex];
            if (current == GamePhase.TieBreak && !CardDatabase.IsRpsSymbol(card)) return false;

            seat.Pending = seat.Deck.TakeFromHand(handIndex);
            seat.Declared = true;
            SendHand(slot);
            SyncPublicState();
            return true;
        }

        private bool CanPlayInTieBreak(int slot) => seats[slot].Deck.HandContains(CardDatabase.IsRpsSymbol);

        private IEnumerator ResolveClash(bool tieBreak)
        {
            CardType[] played = { seats[0].Pending, seats[1].Pending };
            CardType[] active = { played[0], played[1] };
            CardType[] dug = new CardType[2];
            CardType[] laserTaken = new CardType[2];
            bool[] burned = new bool[2];
            int multiplier = Level.DamageMultiplier;

            if (!tieBreak)
            {
                for (int slot = 0; slot < 2; slot++)
                {
                    if (played[slot] == CardType.Match && active[1 - slot] != CardType.None)
                    {
                        burned[1 - slot] = true;
                    }
                }

                foreach (Seat seat in seats) seat.Choice = ChoiceKind.None;
                for (int slot = 0; slot < 2; slot++)
                {
                    IReadOnlyList<CardType> discard = seats[slot].Deck.DiscardPile;
                    bool anythingToDig = false;
                    foreach (CardType card in discard) anythingToDig |= card != CardType.Coffin;

                    if (played[slot] == CardType.Coffin && !burned[slot] && anythingToDig)
                    {
                        OfferChoice(slot, ChoiceKind.Coffin, discard);
                    }
                }

                if (seats[0].Choice != ChoiceKind.None || seats[1].Choice != ChoiceKind.None)
                {
                    yield return ChoicePhase();
                }

                for (int slot = 0; slot < 2; slot++)
                {
                    Seat seat = seats[slot];
                    if (seat.Choice != ChoiceKind.Coffin || seat.ChoiceIndex < 0) continue;
                    dug[slot] = seat.Deck.TakeFromDiscard(seat.ChoiceIndex);
                    active[slot] = dug[slot];
                }

                for (int slot = 0; slot < 2; slot++)
                {
                    if (dug[slot] == CardType.Match && !burned[1 - slot] && active[1 - slot] != CardType.None)
                    {
                        burned[1 - slot] = true;
                    }
                }

                foreach (Seat seat in seats) seat.Choice = ChoiceKind.None;
                for (int slot = 0; slot < 2; slot++)
                {
                    if (active[slot] == CardType.LaserEye && !burned[slot] && seats[1 - slot].Deck.HandCount > 0)
                    {
                        OfferChoice(slot, ChoiceKind.LaserEye, seats[1 - slot].Deck.Hand);
                    }
                }

                if (seats[0].Choice != ChoiceKind.None || seats[1].Choice != ChoiceKind.None)
                {
                    yield return ChoicePhase();
                }

                for (int slot = 0; slot < 2; slot++)
                {
                    Seat seat = seats[slot];
                    if (seat.Choice != ChoiceKind.LaserEye || seat.ChoiceIndex < 0) continue;
                    int victim = 1 - slot;
                    laserTaken[slot] = seats[victim].Deck.DiscardFromHand(seat.ChoiceIndex);
                    SendHand(victim);
                }

                foreach (Seat seat in seats) seat.Choice = ChoiceKind.None;

                for (int slot = 0; slot < 2; slot++)
                {
                    if (!burned[slot]) ApplyEffect(slot, active[slot]);
                }
            }

            CardSymbol symbol0 = burned[0] ? CardSymbol.None : CardDatabase.SymbolOf(active[0]);
            CardSymbol symbol1 = burned[1] ? CardSymbol.None : CardDatabase.SymbolOf(active[1]);

            var result = new ClashResult
            {
                Sequence = lastClash.Value.Sequence + 1,
                Card0 = played[0],
                Card1 = played[1],
                Burned0 = burned[0],
                Burned1 = burned[1],
                Winner = ClashResult.NoWinner,
                WasTieBreak = tieBreak,
                Dug0 = dug[0],
                Dug1 = dug[1],
                LaserTaken0 = laserTaken[0],
                LaserTaken1 = laserTaken[1],
            };

            bool tie = false;

            if (symbol0 == CardSymbol.None && symbol1 == CardSymbol.None)
            {
                if (tieBreak) seats[0].Pot = seats[1].Pot = 0;
            }
            else if (symbol0 == symbol1)
            {
                tie = true;
                result.Tie = true;
                seats[0].Pot += CardDatabase.DamageOf(active[0]) * multiplier;
                seats[1].Pot += CardDatabase.DamageOf(active[1]) * multiplier;
                ties++;
            }
            else
            {
                int winnerSlot = RpsRules.Compare(symbol0, symbol1) > 0 ? 0 : 1;
                int loserSlot = 1 - winnerSlot;
                int damage = CardDatabase.DamageOf(active[winnerSlot]) * multiplier + seats[winnerSlot].Pot;

                seats[loserSlot].Hp = Mathf.Max(0, seats[loserSlot].Hp - damage);
                seats[0].Pot = seats[1].Pot = 0;

                playerStats[winnerSlot].ClashesWon++;
                playerStats[winnerSlot].DamageDealt += damage;
                playerStats[winnerSlot].BiggestHit = Mathf.Max(playerStats[winnerSlot].BiggestHit, damage);

                result.Winner = (sbyte)winnerSlot;
                result.Damage = damage;
            }

            for (int slot = 0; slot < 2; slot++)
            {
                if (played[slot] != CardType.None) playerStats[slot].CardsPlayed++;
                if (burned[1 - slot]) playerStats[slot].Burns++;

                PlayerDeck deck = seats[slot].Deck;
                if (dug[slot] != CardType.None)
                {
                    deck.Discard(played[slot]);
                    if (!burned[slot]) deck.Discard(dug[slot]);
                }
                else if (!burned[slot])
                {
                    deck.Discard(played[slot]);
                }

                seats[slot].Pending = CardType.None;
                seats[slot].Declared = false;
            }

            lastClash.Value = result;
            lastClashTied = tie;
            CheckGameOver();
            PublishStats();
            SyncPublicState();

            SetPhase(GamePhase.Reveal, revealSeconds);
        }

        private void ApplyEffect(int slot, CardType card)
        {
            Seat seat = seats[slot];

            switch (card)
            {
                case CardType.Shuffle:
                    seat.Deck.ShuffleDiscardIntoDeck();
                    break;

                case CardType.ShuffleAndDraw:
                    seat.Deck.ShuffleDiscardIntoDeck();
                    seat.Deck.Draw();
                    SendHand(slot);
                    break;

                case CardType.Eye:
                case CardType.LaserEye:
                    SendOpponentHand(slot);
                    break;
            }
        }

        private void OfferChoice(int slot, ChoiceKind kind, IReadOnlyList<CardType> options)
        {
            Seat seat = seats[slot];
            seat.Choice = kind;
            seat.ChoiceIndex = -1;
            seat.ChoiceOptions = FromBytes(ToBytes(options));
            seat.Choosing = true;

            if (!seat.IsBot)
            {
                ChoiceRpc((byte)kind, ToBytes(options), RpcTarget.Single(seat.ClientId, RpcTargetUse.Temp));
            }
        }

        private IEnumerator ChoicePhase()
        {
            SyncPublicState();
            SetPhase(GamePhase.Choose, chooseSeconds);

            for (int slot = 0; slot < 2; slot++)
            {
                if (seats[slot].IsBot && seats[slot].Choosing) StartCoroutine(BotChoose(slot));
            }

            yield return WaitForPhase(() => !seats[0].Choosing && !seats[1].Choosing);

            foreach (Seat seat in seats) seat.Choosing = false;
            SyncPublicState();
        }

        private bool TrySubmitChoice(int slot, int optionIndex)
        {
            Seat seat = seats[slot];
            if (phase.Value != GamePhase.Choose || !seat.Choosing || seat.ChoiceOptions == null) return false;
            if (optionIndex < 0 || optionIndex >= seat.ChoiceOptions.Length) return false;

            if (seat.Choice == ChoiceKind.Coffin && seat.ChoiceOptions[optionIndex] == CardType.Coffin) return false;

            seat.ChoiceIndex = optionIndex;
            seat.Choosing = false;
            SyncPublicState();
            return true;
        }

        private IEnumerator ShopPhase()
        {
            for (int slot = 0; slot < 2; slot++)
            {
                Seat seat = seats[slot];
                seat.ShopOffer = RollShopOffer();

                List<CardType> all = seat.Deck.AllCards();
                var order = new List<int>(all.Count);
                for (int i = 0; i < all.Count; i++) order.Add(i);
                order.Sort((a, b) =>
                {
                    int byCategory = CardDatabase.Get(all[a]).Category.CompareTo(CardDatabase.Get(all[b]).Category);
                    return byCategory != 0 ? byCategory : all[a].CompareTo(all[b]);
                });

                seat.ShopDeckMap = order.ToArray();
                seat.ShopDeckSorted = new CardType[order.Count];
                for (int i = 0; i < order.Count; i++) seat.ShopDeckSorted[i] = all[order[i]];
                seat.Choosing = true;

                if (!seat.IsBot)
                {
                    ShopRpc(ToBytes(seat.ShopOffer), ToBytes(seat.ShopDeckSorted), RpcTarget.Single(seat.ClientId, RpcTargetUse.Temp));
                }
            }

            SyncPublicState();
            SetPhase(GamePhase.Shop, shopSeconds);

            for (int slot = 0; slot < 2; slot++)
            {
                if (seats[slot].IsBot) StartCoroutine(BotShop(slot));
            }

            yield return WaitForPhase(() => !seats[0].Choosing && !seats[1].Choosing);

            foreach (Seat seat in seats)
            {
                seat.Choosing = false;
                seat.ShopOffer = null;
            }
            SyncPublicState();
        }

        private CardType[] RollShopOffer()
        {
            var pool = new List<CardType>(shopPool);
            int count = Mathf.Min(shopOfferSize, pool.Count);
            var offer = new CardType[count];
            for (int i = 0; i < count; i++)
            {
                int pick = random.Next(pool.Count);
                offer[i] = pool[pick];
                pool.RemoveAt(pick);
            }
            return offer;
        }

        private bool TryShop(int slot, int[] deckIndices, int[] offerIndices)
        {
            Seat seat = seats[slot];
            if (phase.Value != GamePhase.Shop || !seat.Choosing || seat.ShopOffer == null) return false;
            if (deckIndices == null || offerIndices == null) return false;
            if (deckIndices.Length != offerIndices.Length || deckIndices.Length > shopMaxSwaps) return false;

            var usedDeck = new HashSet<int>();
            var usedOffer = new HashSet<int>();
            for (int i = 0; i < deckIndices.Length; i++)
            {
                if (deckIndices[i] < 0 || deckIndices[i] >= seat.ShopDeckMap.Length || !usedDeck.Add(deckIndices[i])) return false;
                if (offerIndices[i] < 0 || offerIndices[i] >= seat.ShopOffer.Length || !usedOffer.Add(offerIndices[i])) return false;
            }

            var indices = new int[deckIndices.Length];
            var bought = new CardType[deckIndices.Length];
            for (int i = 0; i < deckIndices.Length; i++)
            {
                indices[i] = seat.ShopDeckMap[deckIndices[i]];
                bought[i] = seat.ShopOffer[offerIndices[i]];
            }
            seat.Deck.ApplyShopSwaps(indices, bought);

            seat.Choosing = false;
            if (deckIndices.Length > 0) SendHand(slot);
            SyncPublicState();
            return true;
        }

        private void CheckGameOver()
        {
            bool dead0 = seats[0].Hp <= 0;
            bool dead1 = seats[1].Hp <= 0;

            if (dead0 && dead1) winner.Value = WinnerDraw;
            else if (dead0) winner.Value = 1;
            else if (dead1) winner.Value = 0;
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            int slot = SlotOf(clientId);
            if (slot < 0 || seats[slot].Left) return;

            seats[slot].Left = true;
            seats[slot].Vote = PostMatchChoice.None;

            if (phase.Value == GamePhase.GameOver)
            {
                SyncPublicState();
                EvaluateVotes();
                return;
            }

            if (gameLoop != null)
            {
                StopCoroutine(gameLoop);
                gameLoop = null;
            }

            if (winner.Value == WinnerUndecided) winner.Value = (sbyte)(1 - slot);
            FinishMatch();
        }

        private void ResetMatchStats()
        {
            for (int slot = 0; slot < 2; slot++)
            {
                int seriesWins = playerStats[slot].SeriesWins;
                playerStats[slot] = new PlayerMatchStats { SeriesWins = seriesWins };
            }

            ties = 0;
            matchNumber++;
            matchDuration = 0f;
            matchStartedAt = NetworkManager.ServerTime.Time;
            PublishStats();
        }

        private void PublishStats()
        {
            stats.Value = new MatchStats
            {
                Player0 = playerStats[0],
                Player1 = playerStats[1],
                Ties = ties,
                DurationSeconds = matchDuration,
                MatchNumber = matchNumber,
            };
        }

        private void FinishMatch()
        {
            if (winner.Value >= 0) playerStats[winner.Value].SeriesWins++;
            matchDuration = (float)(NetworkManager.ServerTime.Time - matchStartedAt);
            PublishStats();

            foreach (Seat seat in seats)
            {
                seat.Vote = PostMatchChoice.None;
                seat.Declared = false;
                seat.Pending = CardType.None;
            }

            agreedChoice.Value = PostMatchChoice.None;
            SyncPublicState();
            SetPhase(GamePhase.GameOver, 0f);
        }

        private void EvaluateVotes()
        {
            PostMatchChoice agreed = FindAgreedChoice();
            if (agreed == agreedChoice.Value) return;

            if (voteCountdown != null)
            {
                StopCoroutine(voteCountdown);
                voteCountdown = null;
            }

            agreedChoice.Value = agreed;
            if (agreed == PostMatchChoice.None)
            {
                phaseEndsAt.Value = 0;
                return;
            }

            voteCountdown = StartCoroutine(VoteCountdown(agreed));
        }

        private PostMatchChoice FindAgreedChoice()
        {
            Seat a = seats[0];
            Seat b = seats[1];

            if (a.Left && b.Left) return PostMatchChoice.None;
            if (a.Left || b.Left)
            {
                Seat stayed = a.Left ? b : a;
                return stayed.Vote == PostMatchChoice.Lobby ? PostMatchChoice.Lobby : PostMatchChoice.None;
            }

            return a.Vote != PostMatchChoice.None && a.Vote == b.Vote ? a.Vote : PostMatchChoice.None;
        }

        private IEnumerator VoteCountdown(PostMatchChoice choice)
        {
            phaseEndsAt.Value = NetworkManager.ServerTime.Time + voteCountdownSeconds;
            while (NetworkManager.ServerTime.Time < phaseEndsAt.Value)
            {
                yield return null;
                if (!StillRunning()) yield break;
            }

            voteCountdown = null;
            switch (choice)
            {
                case PostMatchChoice.Rematch:
                    StartNewMatch(level.Value);
                    break;
                case PostMatchChoice.NextLevel:
                    StartNewMatch(LevelDatabase.Next(level.Value));
                    break;
                case PostMatchChoice.Lobby:
                    ReturnToLobby();
                    break;
            }
        }

        private void StartNewMatch(int levelIndex)
        {
            if (gameLoop != null) return;

            level.Value = (byte)LevelDatabase.Wrap(levelIndex);
            MatchSettings.LevelIndex = level.Value;
            gameLoop = StartCoroutine(GameLoop());
        }

        private void ReturnToLobby()
        {
            MatchSettings.LevelIndex = level.Value;
            leavingScene = true;

            SceneEventProgressStatus status =
                NetworkManager.SceneManager.LoadScene(GameSession.MainMenuScene, LoadSceneMode.Single);

            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogWarning($"[Game] Could not return to the lobby: {status}");
                leavingScene = false;
                foreach (Seat seat in seats) seat.Vote = PostMatchChoice.None;
                agreedChoice.Value = PostMatchChoice.None;
                phaseEndsAt.Value = 0;
                SyncPublicState();
            }
        }

        private IEnumerator BotDeclare(int slot, bool tieBreak)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(1f, 2.5f));

            IReadOnlyList<CardType> hand = seats[slot].Deck.Hand;
            var options = new List<int>();
            for (int i = 0; i < hand.Count; i++)
            {
                if (!tieBreak || CardDatabase.IsRpsSymbol(hand[i])) options.Add(i);
            }

            if (options.Count > 0)
            {
                TryDeclare(slot, options[random.Next(options.Count)]);
            }
        }

        private IEnumerator BotVote(int slot, PostMatchChoice choice)
        {
            yield return new WaitForSeconds(botVoteDelay);
            botVote = null;

            if (phase.Value != GamePhase.GameOver || seats[1 - slot].Vote != choice) yield break;
            seats[slot].Vote = choice;
            SyncPublicState();
            EvaluateVotes();
        }

        private IEnumerator BotChoose(int slot)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(1f, 2f));

            Seat seat = seats[slot];
            if (!seat.Choosing || seat.ChoiceOptions == null) yield break;

            int best = -1;
            int bestScore = int.MinValue;
            for (int i = 0; i < seat.ChoiceOptions.Length; i++)
            {
                CardType card = seat.ChoiceOptions[i];
                if (seat.Choice == ChoiceKind.Coffin && card == CardType.Coffin) continue;
                int score = CardDatabase.DamageOf(card) * 10 + (CardDatabase.SymbolOf(card) == CardSymbol.Gun ? 5 : 0) + random.Next(5);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            if (best >= 0) TrySubmitChoice(slot, best);
        }

        private IEnumerator BotShop(int slot)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(1.5f, 3f));

            Seat seat = seats[slot];
            if (!seat.Choosing || seat.ShopOffer == null) yield break;

            var mine = new List<int>();
            var offer = new List<int>();
            for (int o = 0; o < seat.ShopOffer.Length && mine.Count < shopMaxSwaps; o++)
            {
                CardDefinition wanted = CardDatabase.Get(seat.ShopOffer[o]);
                if (!wanted.IsUpgraded) continue;

                int pick = -1;
                for (int d = 0; d < seat.ShopDeckSorted.Length; d++)
                {
                    CardDefinition own = CardDatabase.Get(seat.ShopDeckSorted[d]);
                    if (mine.Contains(d) || own.Category != CardCategory.Basic) continue;
                    if (pick < 0 || own.Symbol == wanted.Symbol) pick = d;
                    if (own.Symbol == wanted.Symbol) break;
                }

                if (pick < 0) break;
                mine.Add(pick);
                offer.Add(o);
            }

            TryShop(slot, mine.ToArray(), offer.ToArray());
        }

        private int SlotOf(ulong clientId)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                if (seats[slot].Ready && !seats[slot].IsBot && seats[slot].ClientId == clientId) return slot;
            }
            return -1;
        }

        private void SyncPublicState()
        {
            player0.Value = BuildPublicState(seats[0]);
            player1.Value = BuildPublicState(seats[1]);
        }

        private PlayerPublicState BuildPublicState(Seat seat)
        {
            return new PlayerPublicState
            {
                Assigned = seat.Ready,
                ClientId = seat.ClientId,
                Hp = seat.Hp,
                MaxHp = Level.StartingHp,
                Pot = seat.Pot,
                DeckCount = (byte)(seat.Deck?.DrawCount ?? 0),
                DiscardCount = (byte)(seat.Deck?.DiscardCount ?? 0),
                HandCount = (byte)(seat.Deck?.HandCount ?? 0),
                Declared = seat.Declared,
                MulliganDone = seat.MulliganDone,
                Vote = seat.Vote,
                Left = seat.Left,
                Choosing = seat.Choosing,
            };
        }

        private static FixedString32Bytes ToFixedName(string value)
        {
            value = (value ?? string.Empty).Trim().ToUpperInvariant();
            if (value.Length > NetworkBootstrap.MaxNameLength) value = value.Substring(0, NetworkBootstrap.MaxNameLength);

            var builder = new System.Text.StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (c < 128) builder.Append(c);
            }

            return new FixedString32Bytes(builder.ToString());
        }

        private static byte[] ToBytes(IReadOnlyList<CardType> cards)
        {
            var bytes = new byte[cards.Count];
            for (int i = 0; i < cards.Count; i++) bytes[i] = (byte)cards[i];
            return bytes;
        }

        private static CardType[] FromBytes(byte[] bytes)
        {
            var cards = new CardType[bytes.Length];
            for (int i = 0; i < bytes.Length; i++) cards[i] = (CardType)bytes[i];
            return cards;
        }
    }
}
