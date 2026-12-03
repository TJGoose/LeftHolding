namespace LeftHolding.Core.Bots;

/// <summary>A computer player. Sees only its own <see cref="PlayerView"/>, so it can't cheat.</summary>
public interface IBot
{
    /// <summary>
    /// Called during <see cref="Phase.ChoosingFaceUp"/> (if not yet chosen) and on the bot's turns.
    /// Must return a legal action.
    /// </summary>
    GameAction ChooseAction(PlayerView view);
}
