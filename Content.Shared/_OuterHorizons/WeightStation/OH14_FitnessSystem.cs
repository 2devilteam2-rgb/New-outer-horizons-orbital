using Content.Shared.Damage.Events;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.Humanoid;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Shared._OuterHorizons.WeightStation;

/// <summary>
/// Applies lifting gains to unarmed damage, stamina capacity, and examine text.
/// </summary>
public sealed partial class OH14_FitnessSystem : EntitySystem
{
    [Dependency] private SharedStaminaSystem _stamina = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<OH14_FitnessComponent, GetMeleeDamageEvent>(OnGetMeleeDamage);
        SubscribeLocalEvent<OH14_FitnessComponent, RefreshStaminaCritThresholdEvent>(OnRefreshStamina);
        SubscribeLocalEvent<OH14_FitnessComponent, ExaminedEvent>(OnExamined);
    }

    public void AddPressProgress(EntityUid lifter, float step, float maxMultiplier)
    {
        if (!HasComp<HumanoidProfileComponent>(lifter))
            return;

        var fitness = EnsureComp<OH14_FitnessComponent>(lifter);
        fitness.MaxMultiplier = Math.Max(fitness.MaxMultiplier, maxMultiplier);

        var next = Math.Min(fitness.MaxMultiplier, fitness.Multiplier + step);
        if (Math.Abs(next - fitness.Multiplier) < 0.0001f)
            return;

        fitness.Multiplier = next;
        Dirty(lifter, fitness);
        _stamina.RefreshStaminaCritThreshold(lifter);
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
