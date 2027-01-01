using Robust.Shared.Serialization;

namespace Content.Shared._OuterHorizons.WeightStation;

[Serializable, NetSerializable]
public enum OH14_WeightStationVisuals : byte
{
    BarAttached,
    Lifting,
}
