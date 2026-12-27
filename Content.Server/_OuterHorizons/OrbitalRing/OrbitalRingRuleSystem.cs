using System.Linq;
using System.Numerics;
using Content.Server.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Random;

namespace Content.Server._OuterHorizons.OrbitalRing;

public sealed partial class OrbitalRingRuleSystem : GameRuleSystem<OrbitalRingRuleComponent>
{
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    protected override void Started(Entity<OrbitalRingRuleComponent, GameRuleComponent> rule, ref GameRuleStartedEvent args)
    {
        base.Started(rule, ref args);
        var ring = rule.Comp1;

        if (ring.InnerRadius < 0 || ring.OuterRadius < ring.InnerRadius || !ring.Grids.Any(g => g.Weight > 0))
        {
            Log.Error($"Wrong orbital ring settings in {ToPrettyString(rule.Owner)}");
            return;
        }

        ring.Remaining = ring.Count;
    }

    protected override void ActiveTick(EntityUid uid, OrbitalRingRuleComponent ring, GameRuleComponent gameRule, float frameTime)
    {
        var mapId = _ticker.DefaultMap;
        if (ring.Remaining <= 0 || !_map.MapExists(mapId))
            return;

        for (var i = 0; i < ring.GridsPerTick && ring.Remaining > 0; i++)
        {
            ring.Remaining--;
            SpawnGrid(ring, mapId);
        }
    }

    private void SpawnGrid(OrbitalRingRuleComponent ring, MapId mapId)
    {
        if (!TryFindPosition(ring, mapId, out var position))
        {
            Log.Warning("Orbital ring: no free position, grid skipped");
            return;
        }

        var path = PickGrid(ring).Path;
        if (!_loader.TryLoadGrid(mapId, path, out var grid, offset: position, rot: RobustRandom.NextAngle()))
        {
            Log.Error($"Orbital ring: failed to load grid {path}");
            return;
        }

        InitOrbit(grid.Value);
    }

    private void InitOrbit(EntityUid grid)
    {
        // TODO: call initCircular of your orbit system here, for example:
        // _orbit.InitCircular(grid);
    }

    private bool TryFindPosition(OrbitalRingRuleComponent ring, MapId mapId, out Vector2 position)
    {
        var inner = ring.InnerRadius * ring.InnerRadius;
        var outer = ring.OuterRadius * ring.OuterRadius;

        for (var i = 0; i < ring.PositionAttempts; i++)
        {
            // The square root gives an even density over the whole ring area.
            var radius = MathF.Sqrt(inner + (outer - inner) * RobustRandom.NextFloat());
            position = ring.Center + RobustRandom.NextAngle().ToVec() * radius;

            if (IsFree(mapId, position, ring.MinDistance))
                return true;
        }

        position = default;
        return false;
    }

    private bool IsFree(MapId mapId, Vector2 position, float distance)
    {
        var query = EntityQueryEnumerator<MapGridComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == mapId &&
                Vector2.DistanceSquared(_transform.GetWorldPosition(xform), position) < distance * distance)
                return false;
        }

        return true;
    }

    private OrbitalRingGrid PickGrid(OrbitalRingRuleComponent ring)
    {
        var grids = ring.Grids.Where(g => g.Weight > 0).ToList();
        var roll = RobustRandom.NextFloat() * grids.Sum(g => g.Weight);

        foreach (var grid in grids)
        {
            roll -= grid.Weight;
            if (roll < 0)
                return grid;
        }

        return grids[^1];
    }
}
