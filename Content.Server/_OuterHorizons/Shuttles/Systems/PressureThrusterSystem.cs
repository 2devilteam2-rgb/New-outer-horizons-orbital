using Content.Server.Atmos.EntitySystems;
using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared.Atmos;
using Content.Shared.Examine;
using Robust.Shared.Timing;

namespace Content.Server._OuterHorizons.Shuttles;

public sealed partial class PressureThrusterSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private NodeContainerSystem _nodeContainer = default!;
    [Dependency] private ThrusterSystem _thruster = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PressureThrusterComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<PressureThrusterComponent, ExaminedEvent>(OnExamine);
    }

    private void OnStartup(Entity<PressureThrusterComponent> ent, ref ComponentStartup args)
    {
        // Только сообщаем об ошибках прототипа: менять набор компонентов во время запуска небезопасно.
        if (!HasComp<ThrusterComponent>(ent))
            Log.Error($"{ToPrettyString(ent)} has no ThrusterComponent, add it to the prototype.");

        if (HasComp<ApcPowerReceiverComponent>(ent))
            Log.Error($"{ToPrettyString(ent)} has ApcPowerReceiverComponent, this may break things.");
    }

    private void OnExamine(Entity<PressureThrusterComponent> ent, ref ExaminedEvent args)
    {
        using (args.PushGroup(nameof(PressureThrusterComponent)))
        {
            args.PushMarkup(Loc.GetString($"pressure-thruster-status-{ent.Comp.Status.ToString().ToLowerInvariant()}"));

            if (ent.Comp.Status != PressureThrusterStatus.NoGas)
            {
                args.PushMarkup(Loc.GetString("pressure-thruster-gas",
                    ("temperature", (int) ent.Comp.Temperature),
                    ("mass", (int) MathF.Round(ent.Comp.MolarMass))));
            }

            if (ent.Comp.HasGas && TryComp<ThrusterComponent>(ent, out var thruster))
            {
                args.PushMarkup(Loc.GetString("pressure-thruster-efficiency",
                    ("percent", (int) MathF.Round(thruster.ThrustMultiplier * 100f))));
            }
        }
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
                comp.Status = PressureThrusterStatus.NoGas;
                _thruster.DisableThruster(uid, thruster);
                continue;
            }

            var air = inlet.Air;
            var pressure = air.Pressure;

            UpdateFuel(comp, air);

            if (comp.HasGas)
                _thruster.SetThrustMultiplier(uid, thruster, GetEfficiency(comp));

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

    private void UpdateFuel(PressureThrusterComponent comp, GasMixture air)
    {
        var moles = air.TotalMoles;

        if (moles <= 0f || air.Pressure <= 0f || air.Pressure < comp.PressureConsumption)
        {
            comp.Status = PressureThrusterStatus.NoGas;
            return;
        }

        // Молярная масса смеси - среднее по молям.
        var mass = 0f;
        foreach (var (gas, gasMoles) in air)
        {
            if (gasMoles > 0f)
                mass += gasMoles * _atmosphere.GetGas(gas).MolarMass;
        }

        comp.MolarMass = mass / moles;
        comp.Temperature = air.Temperature;

        if (comp.Temperature < comp.MinTemperature)
            comp.Status = PressureThrusterStatus.TooCold;
        else if (comp.Temperature > comp.MaxTemperature)
            comp.Status = PressureThrusterStatus.TooHot;
        else if (comp.MolarMass < comp.MinMolarMass)
            comp.Status = PressureThrusterStatus.TooLight;
        else if (comp.MolarMass > comp.MaxMolarMass)
            comp.Status = PressureThrusterStatus.TooHeavy;
        else
            comp.Status = PressureThrusterStatus.Ok;
    }

    /// <summary>
    /// Скорость истечения газа пропорциональна sqrt(T / M): горячий и лёгкий газ даёт больше тяги.
    /// </summary>
    private static float GetEfficiency(PressureThrusterComponent comp)
    {
        var ratio = comp.Temperature / comp.ReferenceTemperature * (comp.ReferenceMolarMass / comp.MolarMass);
        return Math.Clamp(MathF.Sqrt(ratio), comp.MinEfficiency, comp.MaxEfficiency);
    }
}
