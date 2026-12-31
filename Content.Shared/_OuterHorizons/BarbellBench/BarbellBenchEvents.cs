using Content.Shared.Actions;

namespace Content.Shared._OuterHorizons.BarbellBench;

public sealed partial class BarbellBenchPerformRepEvent : InstantActionEvent
{
}

/// <summary>
/// Raised on an entity before it enters stamina crit.
/// Used by the barbell bench to pin a lifter under the bar.
/// </summary>
[ByRefEvent]
public record struct BeforeStaminaCritEvent(bool Cancelled = false);
