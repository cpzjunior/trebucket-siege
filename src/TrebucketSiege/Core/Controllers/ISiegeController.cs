using TrebucketSiege.Core.Units;

namespace TrebucketSiege.Core.Controllers;

/// <summary>What the player wants during one step.</summary>
/// <param name="Machine">Orders for the selected trebuchet.</param>
/// <param name="Select">Index of a trebuchet to select, or null.</param>
/// <param name="SelectNext">True to select the next working trebuchet.</param>
public readonly record struct SiegeCommand(MachineCommand Machine = default, int? Select = null, bool SelectNext = false);

/// <summary>
/// Source of commands for the player's side: keyboard, mouse, gamepad or the automatic engineer
/// used to balance the game. Controllers only ask; the battle enforces the same limits for all.
/// </summary>
public interface ISiegeController
{
    /// <summary>Decides what to do in the next step.</summary>
    /// <param name="battle">Read-only view of the battle.</param>
    /// <param name="seconds">Length of the step.</param>
    SiegeCommand GetCommand(IBattleView battle, float seconds);
}
