using System.Globalization;
using Content.Server.Administration;
using Content.Shared._OuterHorizons.WeightStation;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._OuterHorizons.WeightStation;

[AdminCommand(AdminFlags.VarEdit)]
public sealed partial class OH14_SetFitnessCommand : LocalizedEntityCommands
{
    [Dependency] private OH14_FitnessSystem _fitness = default!;

    public override string Command => "oh14_setfitness";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2)
        {
            shell.WriteError(Loc.GetString("shell-wrong-arguments-number"));
            return;
        }

        if (!NetEntity.TryParse(args[0], out var netUid) || !EntityManager.TryGetEntity(netUid, out var uid))
        {
            shell.WriteError(Loc.GetString("shell-invalid-entity-id"));
            return;
        }

        if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var multiplier) &&
            !float.TryParse(args[1], NumberStyles.Float, CultureInfo.CurrentCulture, out multiplier))
        {
            shell.WriteError(Loc.GetString("shell-argument-must-be-number"));
            return;
        }

        var fitness = EntityManager.EnsureComponent<OH14_FitnessComponent>(uid.Value);
        _fitness.SetMultiplier(uid.Value, multiplier, fitness);

        shell.WriteLine(Loc.GetString("cmd-oh14-setfitness-done",
            ("uid", uid.Value),
            ("multiplier", fitness.Multiplier),
            ("max", fitness.MaxMultiplier)));
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHint(Loc.GetString("cmd-oh14-setfitness-hint-uid")),
            2 => CompletionResult.FromHint(Loc.GetString("cmd-oh14-setfitness-hint-multiplier")),
            _ => CompletionResult.Empty,
        };
    }
}
