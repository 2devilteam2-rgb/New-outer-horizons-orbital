using Content.Shared.Actions;
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._OuterHorizons.WeightStation;

public sealed partial class OH14_WeightStationLiftActionEvent : InstantActionEvent
{
}

[Serializable, NetSerializable]
public sealed partial class OH14_WeightStationLiftDoAfterEvent : SimpleDoAfterEvent
{
}
