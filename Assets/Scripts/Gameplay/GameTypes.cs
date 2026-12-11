using System;
using TheRPS.Cards;
using Unity.Netcode;

namespace TheRPS.Gameplay
{
    public enum GamePhase : byte
    {
        WaitingForPlayers,
        Mulligan,
        Declare,
        TieBreak,
        Reveal,
        GameOver,

        Choose,

        Shop,
    }

    public enum ChoiceKind : byte
    {
        None,

        Coffin,

        LaserEye,
    }

    public enum PostMatchChoice : byte
    {
        None,
        Rematch,
        NextLevel,
        Lobby,
    }

    public struct PlayerPublicState : INetworkSerializable, IEquatable<PlayerPublicState>
    {
        public bool Assigned;
        public ulong ClientId;
        public int Hp;
        public int MaxHp;
        public int Pot;
        public byte DeckCount;
        public byte DiscardCount;
        public byte HandCount;
        public bool Declared;
        public bool MulliganDone;

        public PostMatchChoice Vote;

        public bool Left;

        public bool Choosing;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Assigned);
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Hp);
            serializer.SerializeValue(ref MaxHp);
            serializer.SerializeValue(ref Pot);
            serializer.SerializeValue(ref DeckCount);
            serializer.SerializeValue(ref DiscardCount);
            serializer.SerializeValue(ref HandCount);
            serializer.SerializeValue(ref Declared);
            serializer.SerializeValue(ref MulliganDone);
            serializer.SerializeValue(ref Vote);
            serializer.SerializeValue(ref Left);
            serializer.SerializeValue(ref Choosing);
        }

        public bool Equals(PlayerPublicState other) =>
            Assigned == other.Assigned && ClientId == other.ClientId && Hp == other.Hp && MaxHp == other.MaxHp &&
            Pot == other.Pot && DeckCount == other.DeckCount && DiscardCount == other.DiscardCount &&
            HandCount == other.HandCount && Declared == other.Declared && MulliganDone == other.MulliganDone &&
            Vote == other.Vote && Left == other.Left && Choosing == other.Choosing;
    }

    public struct ClashResult : INetworkSerializable, IEquatable<ClashResult>
    {
        public const sbyte NoWinner = -1;

        public int Sequence;
        public CardType Card0;
        public CardType Card1;
        public bool Burned0;
        public bool Burned1;

        public sbyte Winner;
        public int Damage;
        public bool Tie;
        public bool WasTieBreak;

        public CardType Dug0;
        public CardType Dug1;

        public CardType LaserTaken0;
        public CardType LaserTaken1;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Sequence);
            serializer.SerializeValue(ref Card0);
            serializer.SerializeValue(ref Card1);
            serializer.SerializeValue(ref Burned0);
            serializer.SerializeValue(ref Burned1);
            serializer.SerializeValue(ref Winner);
            serializer.SerializeValue(ref Damage);
            serializer.SerializeValue(ref Tie);
            serializer.SerializeValue(ref WasTieBreak);
            serializer.SerializeValue(ref Dug0);
            serializer.SerializeValue(ref Dug1);
            serializer.SerializeValue(ref LaserTaken0);
            serializer.SerializeValue(ref LaserTaken1);
        }

        public bool Equals(ClashResult other) =>
            Sequence == other.Sequence && Card0 == other.Card0 && Card1 == other.Card1 &&
            Burned0 == other.Burned0 && Burned1 == other.Burned1 && Winner == other.Winner &&
            Damage == other.Damage && Tie == other.Tie && WasTieBreak == other.WasTieBreak &&
            Dug0 == other.Dug0 && Dug1 == other.Dug1 &&
            LaserTaken0 == other.LaserTaken0 && LaserTaken1 == other.LaserTaken1;

        public CardType CardOf(int slot) => slot == 0 ? Card0 : Card1;
        public bool BurnedOf(int slot) => slot == 0 ? Burned0 : Burned1;
        public CardType DugOf(int slot) => slot == 0 ? Dug0 : Dug1;

        public CardType LaserTakenBy(int slot) => slot == 0 ? LaserTaken0 : LaserTaken1;

        public CardType ActiveCardOf(int slot) => DugOf(slot) != CardType.None ? DugOf(slot) : CardOf(slot);
    }

    public struct PlayerMatchStats : INetworkSerializable, IEquatable<PlayerMatchStats>
    {
        public int ClashesWon;
        public int DamageDealt;
        public int BiggestHit;
        public int CardsPlayed;

        public int Burns;

        public int SeriesWins;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClashesWon);
            serializer.SerializeValue(ref DamageDealt);
            serializer.SerializeValue(ref BiggestHit);
            serializer.SerializeValue(ref CardsPlayed);
            serializer.SerializeValue(ref Burns);
            serializer.SerializeValue(ref SeriesWins);
        }

        public bool Equals(PlayerMatchStats other) =>
            ClashesWon == other.ClashesWon && DamageDealt == other.DamageDealt && BiggestHit == other.BiggestHit &&
            CardsPlayed == other.CardsPlayed && Burns == other.Burns && SeriesWins == other.SeriesWins;
    }

    public struct MatchStats : INetworkSerializable, IEquatable<MatchStats>
    {
        public PlayerMatchStats Player0;
        public PlayerMatchStats Player1;

        public int Ties;
        public float DurationSeconds;

        public int MatchNumber;

        public PlayerMatchStats Of(int slot) => slot == 0 ? Player0 : Player1;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            Player0.NetworkSerialize(serializer);
            Player1.NetworkSerialize(serializer);
            serializer.SerializeValue(ref Ties);
            serializer.SerializeValue(ref DurationSeconds);
            serializer.SerializeValue(ref MatchNumber);
        }

        public bool Equals(MatchStats other) =>
            Player0.Equals(other.Player0) && Player1.Equals(other.Player1) && Ties == other.Ties &&
            DurationSeconds.Equals(other.DurationSeconds) && MatchNumber == other.MatchNumber;
    }
}
