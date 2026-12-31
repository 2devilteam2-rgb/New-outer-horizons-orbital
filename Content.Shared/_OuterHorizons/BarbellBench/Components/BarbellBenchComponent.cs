using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._OuterHorizons.BarbellBench.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BarbellBenchComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntProtoId OverlayPrototype = "OH14_BarbellBenchOverlayVisual";

    [DataField]
    public string BarbellSlotId = "oh14-aslot-barbell";

    [DataField]
    public string RepSoundCollection = "OH14_BarbellBenchRep";

    [DataField]
    public float RepSoundDelay = 1f;

    [DataField]
    public float RepSoundMaxDistance = 6f;

    [DataField, AutoNetworkedField]
    public bool IsPerformingRep;

    [DataField]
    public float RepDuration = 3.0f;

    [AutoNetworkedField]
    public EntityUid? BarbellRepAction;
}
