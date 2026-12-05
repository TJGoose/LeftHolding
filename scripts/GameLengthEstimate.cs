using System;
using System.Collections.Generic;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// Rough game length for the setup screen, from quick headless bot-vs-bot games with the chosen
/// player count and deck (median turns × an assumed time per turn). Results are cached.
/// </summary>
public static class GameLengthEstimate
{
    private const int Games = 60;

    // Bot turn ≈ think + move (GameDirector), plus a little for popups. Your own turns take longer.
    private const double BotTurnSeconds = 1.2;
    private const double PlayerTurnSeconds = 4.0;

    private static readonly Dictionary<(int Players, DeckSpec Deck), double> Cache = new();

    public static double Minutes(int players, DeckSpec deck)
    {
        if (Cache.TryGetValue((players, deck), out double cached))
            return cached;

        var rules = RuleSet.Default.WithDeck(deck);
        var turns = new List<int>(Games);
        for (int seed = 0; seed < Games; seed++)
            turns.Add(Simulation.PlayOut(players, 1000 + seed, rules).State.TurnCount);
        turns.Sort();

        double medianTurns = turns[Games / 2];
        double secondsPerTurn = ((players - 1) * BotTurnSeconds + PlayerTurnSeconds) / players;
        double minutes = medianTurns * secondsPerTurn / 60.0;

        Cache[(players, deck)] = minutes;
        return minutes;
    }

    public static string Describe(int players, DeckSpec deck)
    {
        int minutes = Math.Max(1, (int)Math.Round(Minutes(players, deck)));
        return $"About {minutes} minute{(minutes == 1 ? "" : "s")} per game";
    }
}
