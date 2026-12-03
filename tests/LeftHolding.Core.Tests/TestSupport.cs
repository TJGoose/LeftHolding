global using Xunit;
global using LeftHolding.Core;
global using static LeftHolding.Core.Tests.TestCards;

namespace LeftHolding.Core.Tests;

/// <summary>Card factories with unique ids, for hand-built scenarios.</summary>
internal static class TestCards
{
    private static int _nextId = 10_000;

    public static Card N(int rank) => Card.Number(Interlocked.Increment(ref _nextId), rank);

    public static Card P(PowerKind power) => Card.OfPower(Interlocked.Increment(ref _nextId), power);
}

/// <summary>
/// Builds a game already in the playing phase with exactly the cards you specify,
/// seat 0 to move, direction +1. Give every seat at least one card.
/// </summary>
internal sealed class Table
{
    public Table(int players, RuleSet? rules = null)
    {
        var state = new GameState(rules ?? RuleSet.Default, players, seed: 1);
        foreach (var p in state.PlayersList)
            p.HasChosenFaceUp = true;
        state.Phase = Phase.Playing;
        state.CurrentSeat = 0;
        Engine = new GameEngine(state, new Random(1));
    }

    public GameEngine Engine { get; }

    public GameState State => Engine.State;

    public Table Hand(int seat, params Card[] cards) { State.PlayersList[seat].HandList.AddRange(cards); return this; }

    public Table FaceUp(int seat, params Card[] cards) { State.PlayersList[seat].FaceUpList.AddRange(cards); return this; }

    public Table FaceDown(int seat, params Card[] cards) { State.PlayersList[seat].FaceDownList.AddRange(cards); return this; }

    /// <summary>Bottom to top.</summary>
    public Table Pile(params Card[] cards) { State.PlayPileList.AddRange(cards); return this; }

    /// <summary>Last card is drawn first.</summary>
    public Table Draw(params Card[] cards) { State.DrawPileList.AddRange(cards); return this; }

    public Table Turn(int seat) { State.CurrentSeat = seat; return this; }

    public IReadOnlyList<GameEvent> Play(int seat, params Card[] cards) =>
        Engine.Apply(new PlayCards(seat, cards.Select(c => c.Id).ToArray()));

    public string? Check(int seat, params Card[] cards) =>
        Engine.Validate(new PlayCards(seat, cards.Select(c => c.Id).ToArray()));
}
