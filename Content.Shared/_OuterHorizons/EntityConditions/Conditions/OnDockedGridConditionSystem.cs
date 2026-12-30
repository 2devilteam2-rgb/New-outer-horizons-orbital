using Content.Shared.EntityConditions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._OuterHorizons.EntityConditions.Conditions;

/// <summary>
/// Marks a grid that is docked to at least one other grid. Managed by the server.
/// </summary>
[RegisterComponent, NetworkedComponent, UnsavedComponent]
public sealed partial class DockedGridComponent : Component;

/// <summary>
/// Returns true if entity is on a grid docked to any other grid.
/// </summary>
public sealed partial class OnDockedGridConditionSystem : EntityConditionSystem<TransformComponent, OnDockedGridCondition>
{
    protected override void Condition(Entity<TransformComponent> entity, ref EntityConditionEvent<OnDockedGridCondition> args)
    {
        args.Result = HasComp<DockedGridComponent>(entity.Comp.GridUid);
    }
}

/// <inheritdoc cref="EntityCondition"/>
public sealed partial class OnDockedGridCondition : EntityConditionBase<OnDockedGridCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype) => string.Empty;
}
