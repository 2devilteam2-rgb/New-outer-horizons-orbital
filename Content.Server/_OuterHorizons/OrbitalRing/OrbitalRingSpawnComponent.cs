using System.Numerics;
using Content.Shared.Dataset;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._OuterHorizons.OrbitalRing;

/// <summary>
/// Similar to GridSpawnComponent, but spawns grids in rings when the station is created.
/// </summary>
[RegisterComponent]
public sealed partial class OrbitalRingSpawnComponent : Component
{
    /// <summary>
    /// Ring center on the station map, usually the position of the celestial body.
    /// </summary>
    [DataField]
    public Vector2 Center;

    /// <summary>
    /// String is just an identifier to make yaml easier.
    /// </summary>
    [DataField(required: true)]
    public Dictionary<string, OrbitalRingSpawnGroup> Groups = new();
}

[DataDefinition]
public sealed partial class OrbitalRingSpawnGroup
{
    [DataField(required: true)]
    public List<ResPath> Paths = new();

    /// <summary>
    /// Relative spawn chance of a path. Paths missing here have weight 1.
    /// </summary>
    [DataField]
    public Dictionary<ResPath, float> Weights = new();

    [DataField(required: true)]
    public float InnerRadius;

    [DataField(required: true)]
    public float OuterRadius;

    /// <summary>
    /// Minimal distance between the origins of a new grid and other grids.
    /// </summary>
    [DataField]
    public float MinDistance = 80f;

    [DataField]
    public int MinCount = 1;

    [DataField]
    public int MaxCount = 1;

    /// <summary>
    /// Components to be added to any spawned grids.
    /// </summary>
    [DataField]
    public ComponentRegistry AddComponents = new();

    [DataField]
    public ProtoId<LocalizedDatasetPrototype>? NameDataset;

    /// <summary>
    /// Use the file name as the grid name. NameDataset overrides it.
    /// </summary>
    [DataField]
    public bool NameGrid;

    [DataField]
    public bool Hide;

    [DataField]
    public bool StationGrid;
}
