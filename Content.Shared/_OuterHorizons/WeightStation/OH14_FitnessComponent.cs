using Robust.Shared.GameStates;

namespace Content.Shared._OuterHorizons.WeightStation;

/// <summary>
/// Round-persistent lifting progress stored on a humanoid.
/// Multiplier starts at 1 and is capped by <see cref="MaxMultiplier"/>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class OH14_FitnessComponent : Component
{
    [DataField, AutoNetworkedField, ViewVariables(VVAccess.ReadWrite)]
    public float Multiplier = 1f;

    [DataField, AutoNetworkedField, ViewVariables(VVAccess.ReadWrite)]
    public float MaxMultiplier = 1.6f;
}
