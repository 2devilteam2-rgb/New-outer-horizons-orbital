using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Robust.Shared.Timing;

namespace Content.Server._OuterHorizons.CustomThruster;

public sealed partial class PressureThrusterSystem : EntitySystem
{
    [Dependency] private NodeContainerSystem _nodeContainer = default!;
    [Dependency] private ThrusterSystem _thruster = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PressureThrusterComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(Entity<PressureThrusterComponent> ent, ref ComponentStartup args)
    {
        // Только сообщаем об ошибках прототипа: менять набор компонентов во время запуска небезопасно.
        if (!HasComp<ThrusterComponent>(ent))
            Log.Error($"{ToPrettyString(ent)} has no ThrusterComponent, add it to the prototype.");

        if (HasComp<ApcPowerReceiverComponent>(ent))
            Log.Error($"{ToPrettyString(ent)} has ApcPowerReceiverComponent, this may break things.");
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<PressureThrusterComponent, ThrusterComponent>();

        while (query.MoveNext(out var uid, out var comp, out var thruster))
        {
            if (curTime < comp.NextExhaust)
                continue;

            comp.NextExhaust = curTime + comp.ExhaustTimeout;

            var found = _nodeContainer.TryGetNode(uid, comp.InletName, out PipeNode? inlet);

            if (!found || inlet == null)
            {
                comp.HasGas = false;
                _thruster.DisableThruster(uid, thruster);
                continue;
            }

            var air = inlet.Air;
            var pressure = air.Pressure;

            comp.HasGas = pressure > 0f && pressure >= comp.PressureConsumption;

            if (!comp.HasGas || !_thruster.CanEnable(uid, thruster))
            {
                _thruster.DisableThruster(uid, thruster);
                continue;
            }

            _thruster.EnableThruster(uid, thruster);

            if (thruster.IsOn && thruster.Firing)
                air.RemoveRatio(comp.PressureConsumption / pressure);
        }
    }
}
