using Content.Server.Shuttles.Components;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Utility;

namespace Content.Server.Shuttles.Systems;

public sealed partial class ThrusterSystem
{
    /// <summary>
    /// Меняет коэффициент тяги и сразу поправляет суммарную тягу шаттла, если двигатель включён.
    /// </summary>
    public void SetThrustMultiplier(EntityUid uid, ThrusterComponent component, float multiplier)
    {
        if (MathF.Abs(component.ThrustMultiplier - multiplier) < 0.01f)
            return;

        var oldThrust = component.EffectiveThrust;
        component.ThrustMultiplier = multiplier;

        var xform = Transform(uid);
        if (!component.IsOn || !TryComp(xform.GridUid, out ShuttleComponent? shuttle))
            return;

        var delta = component.EffectiveThrust - oldThrust;

        switch (component.Type)
        {
            case ThrusterType.Linear:
                var direction = (int) xform.LocalRotation.GetCardinalDir() / 2;
                DebugTools.Assert(shuttle.LinearThrusters[direction].Contains(uid));
                shuttle.LinearThrust[direction] += delta;
                RefreshCenter(uid, shuttle);
                break;
            case ThrusterType.Angular:
                shuttle.AngularThrust += delta * GetInertiaThresholdScale((uid, component), xform);
                break;
        }
    }
}
