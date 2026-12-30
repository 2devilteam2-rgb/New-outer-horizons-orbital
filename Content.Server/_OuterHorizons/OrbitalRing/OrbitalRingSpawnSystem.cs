using System.Diagnostics;
using System.Linq;
using System.Numerics;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Events;
using Content.Server.Station.Systems;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Salvage;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Configuration;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._OuterHorizons.OrbitalRing;

public sealed partial class OrbitalRingSpawnSystem : EntitySystem
{
    private const int PositionAttempts = 20;

    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private MetaDataSystem _metadata = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private ShuttleSystem _shuttle = default!;
    [Dependency] private SharedSalvageSystem _salvage = default!;

    // Maps that already got their ring this round.
    private readonly HashSet<MapId> _filledMaps = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<OrbitalRingSpawnComponent, StationPostInitEvent>(OnStationPostInit);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _filledMaps.Clear();
    }

    private void OnStationPostInit(Entity<OrbitalRingSpawnComponent> ent, ref StationPostInitEvent args)
    {
        if (!_cfg.GetCVar(CCVars.GridFill))
            return;

        var stationGrid = _station.GetLargestGrid(ent.Owner);
        if (stationGrid == null)
            return;

        var mapId = Transform(stationGrid.Value).MapID;

        // Stations can be added mid-round (e.g. when a player joins), the ring must not be spawned again.
        if (!_filledMaps.Add(mapId))
            return;

        var stopwatch = Stopwatch.StartNew();
        var occupied = GetGridPositions(mapId);
        var before = occupied.Count;

        foreach (var (id, group) in ent.Comp.Groups)
        {
            if (group.InnerRadius < 0 || group.OuterRadius < group.InnerRadius ||
                !group.Paths.Any(p => GetWeight(group, p) > 0))
            {
                Log.Error($"Wrong orbital ring group {id} on {ToPrettyString(ent.Owner)}");
                continue;
            }

            var count = _random.Next(group.MinCount, group.MaxCount + 1);

            for (var i = 0; i < count; i++)
            {
                SpawnGrid(ent, group, mapId, occupied);
            }
        }

        Log.Info($"Orbital ring: spawned {occupied.Count - before} grids in {stopwatch.Elapsed.TotalMilliseconds:F0} ms");
    }

    private void SpawnGrid(
        Entity<OrbitalRingSpawnComponent> station,
        OrbitalRingSpawnGroup group,
        MapId mapId,
        List<Vector2> occupied)
    {
        if (!TryFindPosition(station.Comp.Center, group, occupied, out var position))
        {
            Log.Warning("Orbital ring: no free position, grid skipped");
            return;
        }

        var path = PickPath(group);
        if (!_loader.TryLoadGrid(mapId, path, out var grid, offset: position, rot: _random.NextAngle()))
        {
            Log.Error($"Orbital ring: failed to load grid {path}");
            return;
        }

        var uid = grid.Value.Owner;
        occupied.Add(position);

        if (group.NameGrid)
            _metadata.SetEntityName(uid, path.FilenameWithoutExtension);

        if (ProtoMan.Resolve(group.NameDataset, out var dataset))
            _metadata.SetEntityName(uid, _salvage.GetFTLName(dataset, _random.Next()));

        if (group.Hide)
            _shuttle.AddIFFFlag(uid, IFFFlags.HideLabel);

        if (group.StationGrid)
            _station.AddGridToStation(station.Owner, uid);

        EntityManager.AddComponents(uid, group.AddComponents);
        InitOrbit(uid);
    }

    private void InitOrbit(EntityUid grid)
    {
        // TODO: move your initCircular call here from OrbitalRingRuleSystem.
    }

    private bool TryFindPosition(Vector2 center, OrbitalRingSpawnGroup group, List<Vector2> occupied, out Vector2 position)
    {
        var inner = group.InnerRadius * group.InnerRadius;
        var outer = group.OuterRadius * group.OuterRadius;

        for (var i = 0; i < PositionAttempts; i++)
        {
            // The square root gives an even density over the whole ring area.
            var radius = MathF.Sqrt(inner + (outer - inner) * _random.NextFloat());
            position = center + _random.NextAngle().ToVec() * radius;

            if (IsFree(occupied, position, group.MinDistance))
                return true;
        }

        position = default;
        return false;
    }

    private List<Vector2> GetGridPositions(MapId mapId)
    {
        var positions = new List<Vector2>();
        var query = EntityQueryEnumerator<MapGridComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            if (xform.MapID == mapId)
                positions.Add(_transform.GetWorldPosition(xform));
        }

        return positions;
    }

    private static bool IsFree(List<Vector2> occupied, Vector2 position, float distance)
    {
        foreach (var other in occupied)
        {
            if (Vector2.DistanceSquared(other, position) < distance * distance)
                return false;
        }

        return true;
    }

    private static float GetWeight(OrbitalRingSpawnGroup group, ResPath path)
    {
        return group.Weights.GetValueOrDefault(path, 1f);
    }

    private ResPath PickPath(OrbitalRingSpawnGroup group)
    {
        var paths = group.Paths.Where(p => GetWeight(group, p) > 0).ToList();
        var roll = _random.NextFloat() * paths.Sum(p => GetWeight(group, p));

        foreach (var path in paths)
        {
            roll -= GetWeight(group, path);
            if (roll < 0)
                return path;
        }

        return paths[^1];
    }
}
