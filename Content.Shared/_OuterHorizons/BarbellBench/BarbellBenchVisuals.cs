using Robust.Shared.Serialization;

namespace Content.Shared._OuterHorizons.BarbellBench;

[Serializable, NetSerializable]
public enum BarbellBenchState
{
    Idle,
    PerformingRep
}

[Serializable, NetSerializable]
public enum BarbellBenchVisuals : byte
{
    State,
    HasBarbell
}
