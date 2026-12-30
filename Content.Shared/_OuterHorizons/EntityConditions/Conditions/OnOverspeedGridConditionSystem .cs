using Content.Shared.EntityConditions;
using Robust.Shared.Physics.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared._OuterHorizons.EntityConditions.Conditions;

/// <summary>
/// Returns true if entity is on a grid moving faster than 70 m/s.
/// </summary>
public sealed partial class OnOverspeedGridConditionSystem : EntityConditionSystem<TransformComponent, OnOverspeedGridCondition>
{
    protected override void Condition(Entity<TransformComponent> entity, ref EntityConditionEvent<OnOverspeedGridCondition> args)
    {
        args.Result = TryComp<PhysicsComponent>(entity.Comp.GridUid, out var physics) &&
                      physics.LinearVelocity.LengthSquared() > 4900f;
    }
}

/// <inheritdoc cref="EntityCondition"/>
public sealed partial class OnOverspeedGridCondition : EntityConditionBase<OnOverspeedGridCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype) => string.Empty;
}
