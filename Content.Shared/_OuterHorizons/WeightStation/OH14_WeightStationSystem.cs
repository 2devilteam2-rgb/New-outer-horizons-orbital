using Content.Shared.Actions;
using Content.Shared.Buckle.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;

namespace Content.Shared._OuterHorizons.WeightStation;

/// <summary>
/// Lets a buckled humanoid press a slotted barbell, spending stamina and gaining fitness.
/// </summary>
public sealed partial class OH14_WeightStationSystem : EntitySystem
{
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private OH14_FitnessSystem _fitness = default!;
    [Dependency] private ItemSlotsSystem _slots = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<OH14_WeightStationComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<OH14_WeightStationComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<OH14_WeightStationComponent, StrappedEvent>(OnStrapped);
        SubscribeLocalEvent<OH14_WeightStationComponent, UnstrappedEvent>(OnUnstrapped);
        SubscribeLocalEvent<OH14_WeightStationComponent, EntInsertedIntoContainerMessage>(OnBarbellInserted);
        SubscribeLocalEvent<OH14_WeightStationComponent, EntRemovedFromContainerMessage>(OnBarbellRemoved);
        SubscribeLocalEvent<OH14_WeightStationComponent, OH14_WeightStationLiftActionEvent>(OnLiftAction);
        SubscribeLocalEvent<OH14_WeightStationComponent, OH14_WeightStationLiftDoAfterEvent>(OnLiftFinished);
    }

    private void OnMapInit(Entity<OH14_WeightStationComponent> ent, ref MapInitEvent args)
    {
        _actionContainer.EnsureAction(ent.Owner, ref ent.Comp.LiftActionEntity, ent.Comp.LiftAction);
        Dirty(ent);
        UpdateStationVisuals(ent);
    }

    private void OnShutdown(Entity<OH14_WeightStationComponent> ent, ref ComponentShutdown args)
    {
        CancelLift(ent);
    }

    private void OnStrapped(Entity<OH14_WeightStationComponent> ent, ref StrappedEvent args)
    {
        RefreshLiftAction(ent, args.Buckle.Owner);
        UpdateStationVisuals(ent);
    }

    private void OnUnstrapped(Entity<OH14_WeightStationComponent> ent, ref UnstrappedEvent args)
    {
        _actions.RemoveProvidedActions(args.Buckle.Owner, ent.Owner);

        if (ent.Comp.ActiveLift is { } lift && lift.Uid == args.Buckle.Owner)
            CancelLift(ent);

        UpdateStationVisuals(ent);
    }

    private void OnBarbellInserted(Entity<OH14_WeightStationComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID != ent.Comp.SlotId)
            return;

        RefreshSeatedLifters(ent);
        UpdateStationVisuals(ent);
    }

    private void OnBarbellRemoved(Entity<OH14_WeightStationComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != ent.Comp.SlotId)
            return;

        if (TerminatingOrDeleted(ent))
            return;

        CancelLift(ent);
        RefreshSeatedLifters(ent);
        UpdateStationVisuals(ent);
    }

    private void RefreshSeatedLifters(Entity<OH14_WeightStationComponent> ent)
    {
        if (!TryComp<StrapComponent>(ent, out var strap))
            return;

        foreach (var buckled in strap.BuckledEntities)
            RefreshLiftAction(ent, buckled);
    }

    private void OnLiftAction(Entity<OH14_WeightStationComponent> ent, ref OH14_WeightStationLiftActionEvent args)
    {
        if (args.Handled)
            return;

        if (!CanLift(ent, args.Performer))
            return;

        var duration = Math.Max(0.1f, ent.Comp.LiftDuration);
        var doAfter = new DoAfterArgs(
            EntityManager,
            args.Performer,
            duration,
            new OH14_WeightStationLiftDoAfterEvent(),
            ent.Owner,
            target: ent.Owner)
        {
            NeedHand = false,
            BreakOnHandChange = false,
            BreakOnDropItem = false,
            BreakOnMove = true,
            Hidden = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
        };

        if (!_doAfter.TryStartDoAfter(doAfter, out var id))
            return;

        ent.Comp.ActiveLift = id;
        ent.Comp.Lifting = true;
        Dirty(ent);
        UpdateStationVisuals(ent);

        var audioParams = AudioParams.Default.WithMaxDistance(ent.Comp.LiftSoundMaxDistance);
        _audio.PlayPredicted(ent.Comp.LiftSound, ent.Owner, args.Performer, audioParams);

        var name = Identity.Name(args.Performer, EntityManager);
        _popup.PopupEntity(
            Loc.GetString("oh14-barbell-lift-emote-self"),
            Loc.GetString("oh14-barbell-lift-emote", ("name", name)),
            args.Performer,
            args.Performer);

        args.Handled = true;
    }

    private void OnLiftFinished(Entity<OH14_WeightStationComponent> ent, ref OH14_WeightStationLiftDoAfterEvent args)
    {
        ent.Comp.ActiveLift = null;
        ent.Comp.Lifting = false;
        Dirty(ent);
        UpdateStationVisuals(ent);

        if (args.Cancelled)
            return;

        if (!CanLift(ent, args.User, ignoreBusy: true))
            return;

        var barbell = _slots.GetItemOrNull(ent.Owner, ent.Comp.SlotId);
        _stamina.TakeStaminaDamage(args.User, ent.Comp.StaminaCost, source: args.User, with: barbell, visual: true);
        _fitness.AddPressProgress(args.User, ent.Comp.ProgressPerRep, ent.Comp.MaxMultiplier);
    }

    private bool CanLift(Entity<OH14_WeightStationComponent> ent, EntityUid user, bool ignoreBusy = false)
    {
        if (!ignoreBusy && ent.Comp.Lifting)
            return false;

        if (!HasComp<HumanoidProfileComponent>(user))
            return false;

        if (_mobState.IsIncapacitated(user))
            return false;

        if (!TryComp<BuckleComponent>(user, out var buckle) || buckle.BuckledTo != ent.Owner)
            return false;

        if (!HasBarbell(ent))
            return false;

        if (!TryComp<StaminaComponent>(user, out var stamina) || stamina.Critical)
            return false;

        return true;
    }

    private bool HasBarbell(Entity<OH14_WeightStationComponent> ent)
    {
        var item = _slots.GetItemOrNull(ent.Owner, ent.Comp.SlotId);
        return item != null && HasComp<OH14_BarbellComponent>(item.Value);
    }

    private void RefreshLiftAction(Entity<OH14_WeightStationComponent> ent, EntityUid user)
    {
        if (HasBarbell(ent) && HasComp<HumanoidProfileComponent>(user))
        {
            _actions.AddAction(user, ref ent.Comp.LiftActionEntity, ent.Comp.LiftAction, ent.Owner);
            Dirty(ent);
            return;
        }

        _actions.RemoveProvidedActions(user, ent.Owner);
    }

    private void CancelLift(Entity<OH14_WeightStationComponent> ent)
    {
        if (ent.Comp.ActiveLift is { } id)
            _doAfter.Cancel(id);

        ent.Comp.ActiveLift = null;

        if (!ent.Comp.Lifting)
            return;

        ent.Comp.Lifting = false;
        Dirty(ent);
        UpdateStationVisuals(ent);
    }

    private void UpdateStationVisuals(Entity<OH14_WeightStationComponent> ent)
    {
        _appearance.SetData(ent.Owner, OH14_WeightStationVisuals.BarAttached, HasBarbell(ent));
        _appearance.SetData(ent.Owner, OH14_WeightStationVisuals.Lifting, ent.Comp.Lifting);
    }
}
