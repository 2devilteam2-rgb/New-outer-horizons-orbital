using Content.Shared._OuterHorizons.Training;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Events;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server._OuterHorizons.Training;

/// <summary>
/// Applies the pull-density bonus from barbell training without editing PullController.
/// </summary>
public sealed partial class TrainingPullSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private TrainingProgressSystem _training = default!;
    [Dependency] private EntityQuery<FixturesComponent> _fixturesQuery = default!;

    private readonly Dictionary<EntityUid, Dictionary<string, float>> _originalDensities = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PullableComponent, PullStartedMessage>(OnPullStarted);
        SubscribeLocalEvent<PullableComponent, PullStoppedMessage>(OnPullStopped);
        SubscribeLocalEvent<PullableComponent, EntityTerminatingEvent>(OnPullableTerminating);
    }

    private void OnPullStarted(Entity<PullableComponent> ent, ref PullStartedMessage args)
    {
        if (!args.PullerUid.Valid)
            return;

        var reduction = _training.GetPullDensityReduction(args.PullerUid);
        if (reduction <= 0f)
            return;

        ApplyDensityReduction(ent, reduction);
    }

    private void OnPullStopped(Entity<PullableComponent> ent, ref PullStoppedMessage args)
    {
        RestoreDensity(ent);
    }

    private void OnPullableTerminating(Entity<PullableComponent> ent, ref EntityTerminatingEvent args)
    {
        _originalDensities.Remove(ent);
    }

    private void RestoreDensity(EntityUid uid)
    {
        if (!_originalDensities.TryGetValue(uid, out var originalDensities) ||
            !_fixturesQuery.TryComp(uid, out var fixtures))
        {
            _originalDensities.Remove(uid);
            return;
        }

        foreach (var (fixtureId, originalDensity) in originalDensities)
        {
            if (fixtures.Fixtures.TryGetValue(fixtureId, out var fixture))
                _physics.SetDensity(uid, fixtureId, fixture, originalDensity);
        }

        _originalDensities.Remove(uid);
    }

    private void ApplyDensityReduction(EntityUid uid, float reduction)
    {
        if (reduction <= 0f || !_fixturesQuery.TryComp(uid, out var fixtures))
            return;

        reduction = Math.Min(reduction, 0.9f);

        if (!_originalDensities.TryGetValue(uid, out var originalDensities))
        {
            originalDensities = new Dictionary<string, float>();
            foreach (var (fixtureId, fixture) in fixtures.Fixtures)
                originalDensities[fixtureId] = fixture.Density;
            _originalDensities[uid] = originalDensities;
        }
        else
        {
            return;
        }

        var multiplier = 1f - reduction;
        foreach (var (fixtureId, fixture) in fixtures.Fixtures)
        {
            if (originalDensities.TryGetValue(fixtureId, out var originalDensity))
                _physics.SetDensity(uid, fixtureId, fixture, Math.Max(0f, originalDensity * multiplier));
        }
    }
}
