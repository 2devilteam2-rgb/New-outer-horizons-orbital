// Расширение ThrusterComponent. Namespace должен совпадать с оригиналом, иначе partial не объединится.
namespace Content.Server.Shuttles.Components;

public sealed partial class ThrusterComponent
{
    /// <summary>
    /// Коэффициент эффективности топлива. У электрических двигателей всегда 1.
    /// Менять только через ThrusterSystem.SetThrustMultiplier.
    /// </summary>
    [ViewVariables]
    public float ThrustMultiplier = 1f;

    /// <summary>
    /// Фактическая тяга. Везде, где тяга влияет на движение, использовать её вместо Thrust.
    /// </summary>
    [ViewVariables]
    public float EffectiveThrust => Thrust * ThrustMultiplier;

    /// <summary>
    /// Включены ли сейчас свет и звук.
    /// </summary>
    [ViewVariables]
    public bool EffectsActive;
}
