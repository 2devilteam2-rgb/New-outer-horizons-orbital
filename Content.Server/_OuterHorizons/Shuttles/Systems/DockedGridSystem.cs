//
// Created by Outer Horizons project
//

using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Events;
using Content.Shared._OuterHorizons.EntityConditions.Conditions;

namespace Content.Server._OuterHorizons.Shuttles;

/// <summary>
/// Keeps <see cref="DockedGridComponent"/> on grids up to date.
/// </summary>
public sealed partial class DockedGridSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DockEvent>(OnDock);
        SubscribeLocalEvent<UndockEvent>(OnUndock);
    }

    private void OnDock(DockEvent args)
    {
        // Two docks on the same grid don't count as docking to another grid.
        if (args.GridAUid == args.GridBUid)
            return;

        EnsureComp<DockedGridComponent>(args.GridAUid);
        EnsureComp<DockedGridComponent>(args.GridBUid);
    }

    private void OnUndock(UndockEvent args)
    {
        UpdateGrid(args.GridAUid);
        UpdateGrid(args.GridBUid);
    }

    private void UpdateGrid(EntityUid grid)
    {
        if (TerminatingOrDeleted(grid))
            return;

        // The grid may still be docked through another port.
        var query = EntityQueryEnumerator<DockingComponent, TransformComponent>();
        while (query.MoveNext(out var dock, out var xform))
        {
            if (xform.GridUid != grid || dock.DockedWith is not { } other)
                continue;

            if (Transform(other).GridUid != grid)
                return;
        }

        RemComp<DockedGridComponent>(grid);
    }
}
