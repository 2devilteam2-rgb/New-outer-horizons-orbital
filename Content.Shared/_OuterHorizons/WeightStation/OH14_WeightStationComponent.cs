using Content.Shared.DoAfter;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._OuterHorizons.WeightStation;

/// <summary>
/// Furniture that a humanoid can buckle to and press a slotted barbell.
/// Original Outer Horizons implementation.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class OH14_WeightStationComponent : Component
{
    [DataField]
    public string SlotId = "oh14-aslot-barbell";

    [DataField]
    public EntProtoId OverlayPrototype = "OH14_BarbellBenchOverlayVisual";

    [DataField]
    public ResPath OverlayRsi = new("/Textures/_OuterHorizons/Objects/Fun/barbell.rsi");

    /// <summary>
    /// Sprite state shown while the barbell is resting on the station.
    /// </summary>
    [DataField]
    public string RestState = "barbell-overlay-up";

    /// <summary>
    /// Flick animation played for one press.
    /// </summary>
    [DataField]
    public string LiftState = "barbell-up";

    [DataField]
    public float LiftDuration = 3f;

    [DataField]
    public float StaminaCost = 15f;

    /// <summary>
    /// Added to the lifter's fitness multiplier after each completed press.
    /// </summary>
    [DataField]
    public float ProgressPerRep = 0.01f;

    [DataField]
    public float MaxMultiplier = 1.6f;

    [DataField]
    public SoundSpecifier LiftSound = new SoundCollectionSpecifier("OH14_BarbellBenchRep");

    [DataField]
    public float LiftSoundMaxDistance = 6f;

    [DataField]
    public EntProtoId LiftAction = "OH14_ActionBarbellBenchPerformRep";

    [DataField, AutoNetworkedField]
    public EntityUid? LiftActionEntity;

    [DataField, AutoNetworkedField]
    public bool Lifting;

    [DataField]
    public DoAfterId? ActiveLift;
}
