using LeftHolding.Core.Bots;

namespace LeftHolding.Core;

/// <summary>Headless bot-vs-bot games, for tests and balancing.</summary>
public static class Simulation
{
    /// <param name="onStep">Called after every applied action (useful for invariant checks).</param>
    public static GameEngine PlayOut(
        int players,
        int seed,
        RuleSet? rules = null,
        Action<GameEngine, GameAction, IReadOnlyList<GameEvent>>? onStep = null)
    {
        var engine = GameEngine.Start(players, seed, rules, out _);
        var bots = Enumerable.Range(0, players)
            .Select(i => (IBot)new SimpleBot(unchecked(seed * 31 + i)))
            .ToArray();

        int guard = 0;
        while (engine.State.Phase != Phase.Finished)
        {
            if (++guard > 100_000)
                throw new InvalidOperationException("Simulation did not terminate.");

            int seat = engine.State.Phase == Phase.ChoosingFaceUp
                ? engine.State.Players.First(p => !p.HasChosenFaceUp).Seat
                : engine.State.CurrentSeat;

            var action = bots[seat].ChooseAction(engine.ViewFor(seat));
            var events = engine.Apply(action);
            onStep?.Invoke(engine, action, events);
        }

        return engine;
    }

    /// <summary>
    /// Plays a whole match (rounds until one player is left) with bots.
    /// <paramref name="onStep"/> is called after every applied action, with the round's engine.
    /// </summary>
    public static Match PlayOutMatch(
        int players,
        int seed,
        RuleSet? rules = null,
        Action<Match, GameAction, IReadOnlyList<GameEvent>>? onStep = null)
    {
        var match = new Match(players, seed, rules);
        var bots = Enumerable.Range(0, players)
            .Select(i => (IBot)new SimpleBot(unchecked(seed * 31 + i)))
            .ToArray();

        while (!match.IsOver)
        {
            var engine = match.StartNextRound(out _);
            int guard = 0;
            while (engine.State.Phase != Phase.Finished)
            {
                if (++guard > 100_000)
                    throw new InvalidOperationException("Simulation did not terminate.");

                int seat = engine.State.Phase == Phase.ChoosingFaceUp
                    ? engine.State.Players.First(p => !p.HasChosenFaceUp).Seat
                    : engine.State.CurrentSeat;

                var action = bots[seat].ChooseAction(engine.ViewFor(seat));
                var events = engine.Apply(action);
                onStep?.Invoke(match, action, events);
            }

            match.EndRound();
        }

        return match;
    }
}
