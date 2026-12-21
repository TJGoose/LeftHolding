using System.Collections.Generic;
using System.Linq;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>Turns engine events into log lines for the debug HUD.</summary>
public static class EventText
{
    /// <summary>
    /// Title and one-line detail describing the power effect in one action's events, or null if
    /// no power card was played and nothing burned. <paramref name="pileValueAfter"/> is the pile
    /// value once the action resolved (used for See-through).
    /// </summary>
    public static (string Title, string Detail)? PowerEffect(IReadOnlyList<GameEvent> events, int localSeat, int pileValueAfter)
    {
        string Who(int seat) => seat == localSeat ? "You" : $"Player {seat}";
        string GoesAgain(int seat) => seat == localSeat ? "You go again" : $"Player {seat} goes again";

        var played = events.OfType<CardsPlayed>().FirstOrDefault();
        var burned = events.OfType<PileBurned>().FirstOrDefault();
        bool extraTurn = events.OfType<ExtraTurn>().Any();
        bool finished = played is not null && events.OfType<PlayerFinished>().Any(f => f.Seat == played.Seat);

        if (burned is { Reason: BurnReason.SameRankRun })
        {
            return ($"{CountWord(burned.RunLength).ToUpperInvariant()} OF A KIND",
                extraTurn ? $"Pile burned. {GoesAgain(burned.Seat)}" : "Pile burned");
        }

        if (played is null || played.Cards[0].Power is not { } power)
            return null;

        string by = Who(played.Seat);
        return power switch
        {
            PowerKind.Burn => ("BURN",
                extraTurn ? $"{by} burned the pile. {GoesAgain(played.Seat)}" : $"{by} burned the pile"),
            PowerKind.Reset => ("RESET",
                $"{by} reset the pile. Anything can be played"),
            PowerKind.SeeThrough => ("SEE-THROUGH",
                pileValueAfter == 0 ? "Anything can be played" : $"Still need {pileValueAfter} or higher"),
            PowerKind.Reverse when events.OfType<DirectionReversed>().Any() => ("REVERSE",
                "Direction of play reversed"),
            PowerKind.Reverse when extraTurn => ("REVERSE",
                GoesAgain(played.Seat)),
            PowerKind.Reverse => ("REVERSE",
                finished ? $"{by} played it as a last card" : "Cancelled out, direction unchanged"),
            _ => null,
        };
    }

    /// <summary>
    /// Notice for another player picking up the pile ("Player 2 has picked up!"), or null if nobody
    /// did, or it was the local player (who already knows).
    /// </summary>
    public static (string Title, string Detail)? PickUpNotice(IReadOnlyList<GameEvent> events, int localSeat)
    {
        var pickUp = events.OfType<PilePickedUp>().FirstOrDefault();
        if (pickUp is null || pickUp.Seat == localSeat)
            return null;

        int count = pickUp.Cards.Count;
        string detail = $"Took {count} card{(count == 1 ? "" : "s")}";
        if (events.OfType<FaceDownRevealed>().FirstOrDefault() is { } flip)
            detail += $" after a blind flip ({flip.Card})";

        return ($"Player {pickUp.Seat} has picked up!", detail);
    }

    private static string CountWord(int n) => n switch
    {
        3 => "Three",
        4 => "Four",
        5 => "Five",
        6 => "Six",
        7 => "Seven",
        8 => "Eight",
        _ => n.ToString(),
    };

    /// <summary>Returns null for events not worth logging.</summary>
    public static string? Describe(GameEvent e, int localSeat)
    {
        string Who(int seat) => seat == localSeat ? "You" : $"Player {seat}";
        string Cards(IReadOnlyList<Card> cards) => string.Join(" ", cards.Select(c => c.ToString()));

        return e switch
        {
            GameStarted g => $"New deal: {g.PlayersIn} players, {g.DeckSize}-card deck.",
            RoundStarted r => $"--- Round {r.Round} ---",
            FaceUpChosen f => $"{Who(f.Seat)} placed {Cards(f.Cards)} face-up.",
            PlayStarted p => $"{Who(p.FirstSeat)} {(p.FirstSeat == localSeat ? "go" : "goes")} first.",
            CardsPlayed c => $"{Who(c.Seat)} played {Cards(c.Cards)}{(c.From == CardSource.FaceDown ? " (blind)" : "")}.",
            FaceDownRevealed r => $"{Who(r.Seat)} flipped a {r.Card}.",
            PilePickedUp p => $"{Who(p.Seat)} picked up {p.Cards.Count} cards.",
            PileBurned { Reason: BurnReason.SameRankRun } b => $"{CountWord(b.RunLength)} of a kind! {b.Count} cards burned.",
            PileBurned b => $"Burn! {b.Count} cards gone.",
            DirectionReversed => "Direction reversed.",
            ExtraTurn x => $"{Who(x.Seat)} {(x.Seat == localSeat ? "go" : "goes")} again.",
            CardsDrawn { Cards: { } drawn } => $"You drew {Cards(drawn)}.",
            PlayerFinished f => $"{Who(f.Seat)} {(f.Seat == localSeat ? "are" : "is")} safe this round (place {f.Place}).",
            GameOver g => $"{Who(g.Loser)} {(g.Loser == localSeat ? "are" : "is")} left holding the cards!" +
                          (g.Stalled ? " (turn limit reached)" : ""),
            PlayerEliminated p => $"{Who(p.Seat)} {(p.Seat == localSeat ? "were" : "was")} shot! {p.PlayersLeft} left.",
            MatchOver m => m.Winner == localSeat ? "You win the match!" : $"Player {m.Winner} wins the match!",
            _ => null,
        };
    }
}
