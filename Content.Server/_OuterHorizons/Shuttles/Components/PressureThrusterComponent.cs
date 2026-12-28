namespace Content.Server._OuterHorizons.Shuttles;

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
    /// Температура газа (К), при которой коэффициент температуры равен 1.
    /// </summary>
    [DataField]
    public float ReferenceTemperature = 293.15f;

    /// <summary>
    /// Молярная масса газа (г/моль), при которой коэффициент массы равен 1. 28 - азот.
    /// </summary>
    [DataField]
    public float ReferenceMolarMass = 28f;

    /// <summary>
    /// Рабочий диапазон температур газа, К.
    /// </summary>
    [DataField]
    public float MinTemperature = 150f;

    [DataField]
    public float MaxTemperature = 1500f;

    /// <summary>
    /// Рабочий диапазон молярной массы смеси, г/моль.
    /// </summary>
    [DataField]
    public float MinMolarMass = 2f;

    [DataField]
    public float MaxMolarMass = 130f;

    /// <summary>
    /// Границы итогового множителя тяги.
    /// </summary>
    [DataField]
    public float MinEfficiency = 0.25f;

    [DataField]
    public float MaxEfficiency = 3f;

    [ViewVariables]
    public PressureThrusterStatus Status = PressureThrusterStatus.NoGas;

    /// <summary>
    /// Подходит ли газ в трубе. Без этого двигатель не включается.
    /// </summary>
    [ViewVariables]
    public bool HasGas => Status == PressureThrusterStatus.Ok;

    [ViewVariables]
    public float Temperature;

    [ViewVariables]
    public float MolarMass;

    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan NextExhaust = TimeSpan.Zero;
}

public enum PressureThrusterStatus : byte
{
    Ok,
    NoGas,
    TooCold,
    TooHot,
    TooLight,
    TooHeavy,
}
