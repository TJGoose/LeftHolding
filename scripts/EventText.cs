using System.Collections.Generic;
using System.Linq;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>Turns engine events into log lines for the debug HUD.</summary>
public static class EventText
{
    /// <summary>Returns null for events not worth logging.</summary>
    public static string? Describe(GameEvent e, int localSeat)
    {
        string Who(int seat) => seat == localSeat ? "You" : $"Seat {seat}";
        string Cards(IReadOnlyList<Card> cards) => string.Join(" ", cards.Select(c => c.ToString()));

        return e switch
        {
            GameStarted g => $"New deal: {g.PlayerCount} players, {g.DeckSize}-card deck.",
            FaceUpChosen f => $"{Who(f.Seat)} placed {Cards(f.Cards)} face-up.",
            PlayStarted p => $"{Who(p.FirstSeat)} {(p.FirstSeat == localSeat ? "go" : "goes")} first.",
            CardsPlayed c => $"{Who(c.Seat)} played {Cards(c.Cards)}{(c.From == CardSource.FaceDown ? " (blind)" : "")}.",
            FaceDownRevealed r => $"{Who(r.Seat)} flipped a {r.Card}.",
            PilePickedUp p => $"{Who(p.Seat)} picked up {p.Cards.Count} cards.",
            PileBurned { Reason: BurnReason.FourOfAKind } b => $"Four of a kind! {b.Count} cards burned.",
            PileBurned b => $"Burn! {b.Count} cards gone.",
            DirectionReversed => "Direction reversed.",
            ExtraTurn x => $"{Who(x.Seat)} {(x.Seat == localSeat ? "go" : "goes")} again.",
            CardsDrawn { Cards: { } drawn } => $"You drew {Cards(drawn)}.",
            PlayerFinished f => $"{Who(f.Seat)} {(f.Seat == localSeat ? "are" : "is")} out - place {f.Place}.",
            GameOver g => $"{Who(g.Loser)} {(g.Loser == localSeat ? "are" : "is")} left holding the cards!" +
                          (g.Stalled ? " (turn limit reached)" : ""),
            _ => null,
        };
    }
}
