namespace Net7ClientManager.Services;

using Net7ClientManager.Models;

/// <summary>
/// Original Earth &amp; Beyond keyboard defaults for the commands the manager
/// drives. A pristine client does not materialize keymap.ini until the player
/// changes/saves Control Options, so these are only consulted when that file
/// does not exist. Do not add uncertain mappings here.
/// </summary>
internal static class GameDefaultKeyBindings
{
    private static readonly IReadOnlyDictionary<GameCommand, string> sourceTexts =
        new Dictionary<GameCommand, string>
        {
            [GameCommand.FireAll] = "F",
            [GameCommand.TargetNearestNavigation] = "W",
            [GameCommand.TargetNearestObject] = "X",
            [GameCommand.NextContextTarget] = "D",
            [GameCommand.PreviousContextTarget] = "C",
            [GameCommand.NextTarget] = "N",
            [GameCommand.PreviousTarget] = "P",
            [GameCommand.Warp] = "Q",
            [GameCommand.Formation] = "T",
            [GameCommand.FireActivateSlot1] = "1",
            [GameCommand.FireActivateSlot2] = "2",
            [GameCommand.FireActivateSlot3] = "3",
            [GameCommand.FireActivateSlot4] = "4",
            [GameCommand.FireActivateSlot5] = "5",
            [GameCommand.FireActivateSlot6] = "6",
        };

    public static IReadOnlyDictionary<GameCommand, string> All => sourceTexts;

    public static string? GetSourceText(GameCommand command)
    {
        return sourceTexts.TryGetValue(command, out var sourceText)
            ? sourceText
            : null;
    }
}
