using Content.Shared.Damage.Components;
using Content.Shared.Damage.Events;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.Humanoid;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.GameStates;
using Robust.Shared.ViewVariables;

namespace Content.Shared._OuterHorizons.WeightStation;

/// <summary>
/// Applies lifting gains to unarmed damage, stamina capacity, and examine text.
/// </summary>
public sealed partial class OH14_FitnessSystem : EntitySystem
{
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private IViewVariablesManager _vvm = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<OH14_FitnessComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<OH14_FitnessComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<OH14_FitnessComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<OH14_FitnessComponent, ComponentRemove>(OnRemove);
        SubscribeLocalEvent<OH14_FitnessComponent, AfterAutoHandleStateEvent>(OnHandleState);
        SubscribeLocalEvent<OH14_FitnessComponent, GetMeleeDamageEvent>(OnGetMeleeDamage);
        SubscribeLocalEvent<OH14_FitnessComponent, RefreshStaminaCritThresholdEvent>(OnRefreshStamina);
        SubscribeLocalEvent<OH14_FitnessComponent, ExaminedEvent>(OnExamined);

        var vv = _vvm.GetTypeHandler<OH14_FitnessComponent>();
        vv.AddPath(nameof(OH14_FitnessComponent.Multiplier), (_, comp) => comp.Multiplier, SetMultiplierVV);
        vv.AddPath(nameof(OH14_FitnessComponent.MaxMultiplier), (_, comp) => comp.MaxMultiplier, SetMaxMultiplierVV);
    }

    public override void Shutdown()
    {
        var vv = _vvm.GetTypeHandler<OH14_FitnessComponent>();
        vv.RemovePath(nameof(OH14_FitnessComponent.Multiplier));
        vv.RemovePath(nameof(OH14_FitnessComponent.MaxMultiplier));
        base.Shutdown();
    }

    public void AddPressProgress(EntityUid lifter, float step, float maxMultiplier)
    {
        if (!HasComp<HumanoidProfileComponent>(lifter))
            return;

        var fitness = EnsureComp<OH14_FitnessComponent>(lifter);
        fitness.MaxMultiplier = Math.Max(fitness.MaxMultiplier, maxMultiplier);
        SetMultiplier(lifter, fitness.Multiplier + step, fitness);
    }

    public void SetMultiplier(EntityUid uid, float multiplier, OH14_FitnessComponent? fitness = null)
    {
        if (!Resolve(uid, ref fitness))
            return;

        var max = Math.Max(fitness.MaxMultiplier, 1f);
        var clamped = Math.Clamp(multiplier, 1f, max);
        if (Math.Abs(clamped - fitness.Multiplier) < 0.0001f)
        {
            RefreshStamina(uid);
            return;
        }

        fitness.Multiplier = clamped;
        Dirty(uid, fitness);
        RefreshStamina(uid);
    }

    private void OnStartup(Entity<OH14_FitnessComponent> ent, ref ComponentStartup args)
    {
        RefreshStamina(ent.Owner);
    }

    private void OnMapInit(Entity<OH14_FitnessComponent> ent, ref MapInitEvent args)
    {
        RefreshStamina(ent.Owner);
    }

    private void OnShutdown(Entity<OH14_FitnessComponent> ent, ref ComponentShutdown args)
    {
        RefreshStamina(ent.Owner);
    }

    private void OnRemove(Entity<OH14_FitnessComponent> ent, ref ComponentRemove args)
    {
        RefreshStamina(ent.Owner);
    }

    private void OnHandleState(Entity<OH14_FitnessComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        RefreshStamina(ent.Owner);
    }

    private void SetMultiplierVV(EntityUid uid, float value, OH14_FitnessComponent? comp)
    {
        SetMultiplier(uid, value, comp);
    }

    private void SetMaxMultiplierVV(EntityUid uid, float value, OH14_FitnessComponent? comp)
    {
        if (!Resolve(uid, ref comp))
            return;

        comp.MaxMultiplier = Math.Max(value, 1f);
        SetMultiplier(uid, comp.Multiplier, comp);
        Dirty(uid, comp);
    }

    private void RefreshStamina(EntityUid uid)
    {
        // Entity deletion can remove Stamina before Fitness, and Resolve logs an error in that case.
        if (TerminatingOrDeleted(uid) || !HasComp<StaminaComponent>(uid))
            return;

        _stamina.RefreshStaminaCritThreshold(uid);
    }

    private void OnGetMeleeDamage(Entity<OH14_FitnessComponent> ent, ref GetMeleeDamageEvent args)
    {
        if (args.User != ent.Owner || args.Weapon != ent.Owner)
            return;

        if (ent.Comp.Multiplier <= 1f)
            return;

        args.Damage *= ent.Comp.Multiplier;
    }

    private void OnRefreshStamina(Entity<OH14_FitnessComponent> ent, ref RefreshStaminaCritThresholdEvent args)
    {
        if (ent.Comp.LifeStage >= ComponentLifeStage.Stopping)
            return;

        if (ent.Comp.Multiplier <= 1f)
            return;

        args.ThresholdValue *= ent.Comp.Multiplier;
    }

    private void OnExamined(Entity<OH14_FitnessComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        var max = Math.Max(ent.Comp.MaxMultiplier, 1f);
        var halfway = 1f + (max - 1f) * 0.5f;

        if (ent.Comp.Multiplier + 0.0001f >= max)
        {
            args.PushMarkup(Loc.GetString("oh14-fitness-examine-buff"));
            return;
        }

        if (ent.Comp.Multiplier + 0.0001f >= halfway)
            args.PushMarkup(Loc.GetString("oh14-fitness-examine-toned"));
    }
}
