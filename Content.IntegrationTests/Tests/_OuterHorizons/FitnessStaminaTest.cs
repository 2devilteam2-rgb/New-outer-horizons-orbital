using Content.IntegrationTests.Tests.Movement;
using Content.Shared._OuterHorizons.WeightStation;
using Content.Shared.Damage.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._OuterHorizons;

/// <summary>
/// Fitness stamina capacity must refresh when the component is added, edited, or removed.
/// </summary>
public sealed class FitnessStaminaTest : MovementTest
{
    [Test]
    public async Task FitnessLifecycleRefreshesStaminaCritThreshold()
    {
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<StaminaComponent>(SPlayer).CritThreshold, Is.EqualTo(100f).Within(0.01f));

            var fitness = SEntMan.EnsureComponent<OH14_FitnessComponent>(SPlayer);
            Assert.That(SEntMan.GetComponent<StaminaComponent>(SPlayer).CritThreshold, Is.EqualTo(100f).Within(0.01f));

            var system = SEntMan.System<OH14_FitnessSystem>();
            system.SetMultiplier(SPlayer, 1.3f, fitness);
            Assert.That(fitness.Multiplier, Is.EqualTo(1.3f).Within(0.0001f));
            Assert.That(SEntMan.GetComponent<StaminaComponent>(SPlayer).CritThreshold, Is.EqualTo(130f).Within(0.01f));

            system.SetMultiplier(SPlayer, 9f, fitness);
            Assert.That(fitness.Multiplier, Is.EqualTo(1.6f).Within(0.0001f));
            Assert.That(SEntMan.GetComponent<StaminaComponent>(SPlayer).CritThreshold, Is.EqualTo(160f).Within(0.01f));

            SEntMan.RemoveComponent<OH14_FitnessComponent>(SPlayer);
            Assert.That(SEntMan.GetComponent<StaminaComponent>(SPlayer).CritThreshold, Is.EqualTo(100f).Within(0.01f));
        });
    }
}
