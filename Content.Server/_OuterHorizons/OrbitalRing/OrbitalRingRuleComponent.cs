using System.Numerics;
using Robust.Shared.Utility;

namespace Content.Server._OuterHorizons.OrbitalRing;

/// <summary>
/// Settings of a ring of grids spawned around a point of the main map.
/// </summary>
[RegisterComponent]
public sealed partial class OrbitalRingRuleComponent : Component
{
    /// <summary>
    /// Ring center, usually the position of the celestial body.
    /// </summary>
    [DataField]
    public Vector2 Center;

    /// <summary>
    /// Must be bigger than the radius of the celestial body.
    /// </summary>
    [DataField]
    public float InnerRadius = 500f;

    [DataField]
    public float OuterRadius = 1000f;

    /// <summary>
    /// How many grids to spawn.
    /// </summary>
    [DataField]
    public int Count = 20;

    /// <summary>
    /// Minimal distance between the origins of a new grid and other grids.
    /// </summary>
    [DataField]
    public float MinDistance = 80f;

    [DataField]
    public int PositionAttempts = 20;

    [DataField]
    public int GridsPerTick = 1;

    [DataField(required: true)]
    public List<OrbitalRingGrid> Grids = new();

    /// <summary>
    /// Grids still waiting to be spawned.
    /// </summary>
    [ViewVariables]
    public int Remaining;
}

[DataDefinition]
public sealed partial class OrbitalRingGrid
{
    [DataField(required: true)]
    public ResPath Path;

    /// <summary>
    /// Relative spawn chance: 2 is picked twice as often as 1.
    /// </summary>
    [DataField]
    public float Weight = 1f;
}
