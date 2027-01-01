using Content.IntegrationTests.Tests.Movement;
using Robust.Client.GameObjects;
using Content.Shared._OuterHorizons.WeightStation;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Damage.Components;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._OuterHorizons;

/// <summary>
/// Buckling onto a weight station must not crash a Debug client, including with a slotted barbell.
/// </summary>
public sealed class WeightStationBuckleTest : MovementTest
{
    [Test]
    public async Task BuckleChairWithoutBarbell()
    {
        await SpawnTarget("OH14_BarbellChair");
        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.HasComponent<SpriteComponent>(CTarget!.Value), Is.True, "Chair is missing a client sprite.");
            var childCount = 0;
            var enumerator = CEntMan.GetComponent<TransformComponent>(CTarget.Value).ChildEnumerator;
            while (enumerator.MoveNext(out _))
                childCount++;
            Assert.That(childCount, Is.GreaterThan(0), "Expected the client visualizer to spawn a barbell overlay.");
        });
        await PredictClientBuckle();
        await RunTicks(10);

        Assert.That(Comp<BuckleComponent>(Player).Buckled, Is.True);
        Assert.That(Comp<BuckleComponent>(Player).BuckledTo, Is.EqualTo(STarget));
    }

    [Test]
    public async Task ClientPredictedBuckleResetDoesNotCrash()
    {
        await SpawnTarget("OH14_BarbellChair");
        await Client.WaitPost(() =>
        {
            var buckle = CEntMan.System<SharedBuckleSystem>();
            Assert.That(buckle.TryBuckle(CPlayer, CPlayer, CTarget!.Value), Is.True);
        });
        await RunTicks(15);

        // Server never received the buckle, so prediction reset should restore the unbuckled state.
        Assert.That(Comp<BuckleComponent>(Player).Buckled, Is.False);
    }

    [Test]
    public async Task ClientPredictedBarbellInsertResetDoesNotCrash()
    {
        await SpawnTarget("OH14_BarbellChair");
        var barbell = await Spawn("OH14_Barbell");
        await Pickup(barbell);

        await Client.WaitPost(() =>
        {
            var slots = CEntMan.System<ItemSlotsSystem>();
            Assert.That(slots.TryInsert(CTarget!.Value, "oh14-aslot-barbell", CEntMan.GetEntity(barbell), CPlayer), Is.True);
        });
        await RunTicks(15);
    }

    [Test]
    public async Task PredictedInsertBarbellThenBuckleChair()
    {
        await SpawnTarget("OH14_BarbellChair");
        var barbell = await Spawn("OH14_Barbell");
        await Pickup(barbell);
        await Interact();
        await RunTicks(10);

        await PredictClientBuckle();
        await RunTicks(15);

        Assert.That(Comp<BuckleComponent>(Player).Buckled, Is.True);
        Assert.That(Comp<BuckleComponent>(Player).BuckledTo, Is.EqualTo(STarget));
    }

    [Test]
    public async Task BuckleChairWithBarbellAndPress()
    {
        await BuckleWithBarbellAndPress("OH14_BarbellChair");
    }

    [Test]
    public async Task BuckleBenchWithBarbellAndPress()
    {
        await BuckleWithBarbellAndPress("OH14_BarbellBench");
    }

    private async Task BuckleWithBarbellAndPress(string stationProto)
    {
        await SpawnTarget(stationProto);

        EntityUid barbell = default;
        await Server.WaitPost(() =>
        {
            barbell = SEntMan.SpawnAtPosition("OH14_Barbell", SEntMan.GetCoordinates(TargetCoords));
            var slots = SEntMan.System<ItemSlotsSystem>();
            Assert.That(slots.TryInsert(STarget!.Value, "oh14-aslot-barbell", barbell, user: null), Is.True);
        });
        await RunTicks(10);

        await PredictClientBuckle();
        await RunTicks(15);

        Assert.That(Comp<BuckleComponent>(Player).Buckled, Is.True);
        Assert.That(Comp<BuckleComponent>(Player).BuckledTo, Is.EqualTo(STarget));

        var startStamina = Comp<StaminaComponent>(Player).StaminaDamage;
        EntityUid? action = null;
        await Server.WaitPost(() =>
        {
            var station = SEntMan.GetComponent<OH14_WeightStationComponent>(STarget!.Value);
            action = station.LiftActionEntity;
            Assert.That(action, Is.Not.Null);
            var actions = SEntMan.System<Content.Shared.Actions.SharedActionsSystem>();
            var actionEnt = actions.GetAction(action!.Value);
            Assert.That(actionEnt, Is.Not.Null);
            actions.PerformAction(SPlayer, actionEnt!.Value);
        });

        await RunTicks(120);

        Assert.That(Comp<StaminaComponent>(Player).StaminaDamage, Is.GreaterThan(startStamina));
        Assert.That(SEntMan.HasComponent<OH14_FitnessComponent>(SPlayer), Is.True);
        Assert.That(SEntMan.GetComponent<OH14_FitnessComponent>(SPlayer).Multiplier, Is.GreaterThan(1f));

        await Server.WaitAssertion(() =>
        {
            var containers = SEntMan.System<SharedContainerSystem>();
            Assert.That(containers.TryGetContainer(STarget!.Value, "oh14-aslot-barbell", out var slot), Is.True);
            Assert.That(slot!.Contains(barbell), Is.True);
        });
    }

    private async Task PredictClientBuckle()
    {
        // Predict the buckle on the client first so the next game state has to reset prediction.
        await Client.WaitPost(() =>
        {
            var buckle = CEntMan.System<SharedBuckleSystem>();
            Assert.That(buckle.TryBuckle(CPlayer, CPlayer, CTarget!.Value), Is.True);
            Assert.That(CEntMan.GetComponent<BuckleComponent>(CPlayer).Buckled, Is.True);
        });

        await Interact();
        await RunTicks(10);
    }
}
