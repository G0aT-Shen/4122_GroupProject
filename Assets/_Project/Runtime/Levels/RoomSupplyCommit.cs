using UnityEngine;

namespace Whisper.Levels
{
    /// <summary>A receipt captured around a successful real settlement; presentation cannot settle it again.</summary>
    public readonly struct RoomSupplyCommit
    {
        public readonly string NodeId, OfferId;
        public readonly RoomKind Kind;
        public readonly Vector3 WorldPosition;
        public readonly float HealthBefore, HealthAfter;
        public readonly int SanBefore, SanAfter, CoinsBefore, CoinsAfter;
        public RoomSupplyCommit(string nodeId, string offerId, RoomKind kind, Vector3 worldPosition,
            float healthBefore, float healthAfter, int sanBefore, int sanAfter, int coinsBefore, int coinsAfter)
        { NodeId=nodeId;OfferId=offerId;Kind=kind;WorldPosition=worldPosition;HealthBefore=healthBefore;HealthAfter=healthAfter;
            SanBefore=sanBefore;SanAfter=sanAfter;CoinsBefore=coinsBefore;CoinsAfter=coinsAfter; }
    }
}
