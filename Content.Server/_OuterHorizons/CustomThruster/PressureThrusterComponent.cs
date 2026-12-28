namespace Content.Server._OuterHorizons.CustomThruster;

/// <summary>
/// Двигатель, работающий от давления газа в трубе. Требует ThrusterComponent и NodeContainer с трубой.
/// </summary>
[RegisterComponent]
public sealed partial class PressureThrusterComponent : Component
{
    [DataField]
    public string InletName = "inlet";

    /// <summary>
    /// На сколько кПа падает давление в трубе за один выхлоп.
    /// </summary>
    [DataField]
    public float PressureConsumption = 100f;

    [DataField]
    public TimeSpan ExhaustTimeout = TimeSpan.FromSeconds(0.5);

    /// <summary>
    /// Хватает ли газа в трубе. Без газа двигатель не включается.
    /// </summary>
    [ViewVariables]
    public bool HasGas;

    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan NextExhaust = TimeSpan.Zero;
}
