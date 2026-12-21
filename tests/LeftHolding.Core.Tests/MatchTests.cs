namespace LeftHolding.Core.Tests;

/// <summary>Matches: rounds until one player is left; eliminated seats sit the later rounds out.</summary>
public class MatchTests
{
    // ---- a round with eliminated seats -------------------------------------------------------

    [Fact]
    public void EliminatedSeatsAreDealtNothingAndDeckSuitsThePlayersLeft()
    {
        var engine = GameEngine.Start(6, seed: 3, rules: null, eliminated: new[] { 1, 4 }, out var events);

        // 4 players left: the 66-card deck.
        Assert.Equal(66, engine.State.TotalCards);
        Assert.Equal(66, engine.State.Deck.Size);
        Assert.Equal(4, engine.State.PlayersIn);
        foreach (int seat in new[] { 1, 4 })
        {
            var p = engine.State.Players[seat];
            Assert.True(p.IsEliminated);
            Assert.True(p.IsOut);
            Assert.True(p.HasChosenFaceUp);
            Assert.Equal(0, p.CardsLeft);
        }

        Assert.Equal(new[] { 0, 2, 3, 5 }, events.OfType<CardsDealt>().Select(d => d.Seat).ToArray());
        var started = Assert.Single(events.OfType<GameStarted>());
        Assert.Equal(6, started.PlayerCount);
        Assert.Equal(4, started.PlayersIn);
        Assert.Equal(new[] { 1, 4 }, started.Eliminated);
    }

    [Fact]
    public void EliminatedSeatsCannotAct()
    {
        var engine = GameEngine.Start(3, seed: 3, rules: null, eliminated: new[] { 2 }, out _);

        Assert.Equal("You're out of this match.", engine.Validate(new ChooseFaceUp(2, Array.Empty<int>())));
        Assert.Equal("You're out of this match.", engine.Validate(new PickUpPile(2)));
    }

    [Fact]
    public void PlayStartsWithoutTheEliminatedChoosingAndNeverOnThem()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var engine = GameEngine.Start(4, seed, rules: null, eliminated: new[] { 0, 2 }, out _);
            foreach (int seat in new[] { 1, 3 })
            {
                var hand = engine.State.Players[seat].Hand.Take(3).Select(c => c.Id).ToArray();
                engine.Apply(new ChooseFaceUp(seat, hand));
            }

            Assert.Equal(Phase.Playing, engine.State.Phase);
            Assert.Contains(engine.State.CurrentSeat, new[] { 1, 3 });
        }
    }

    [Fact]
    public void AtLeastTwoPlayersMustBeLeft()
    {
        Assert.Throws<ArgumentException>(() =>
            GameEngine.Start(3, seed: 1, rules: null, eliminated: new[] { 0, 1 }, out _));
    }

    [Fact]
    public void ChosenBurnRunLongerThanTheDeckAllowsBecomesAllCopies()
    {
        var rules = RuleSet.Default with { SameRankBurnLength = 6 };

        Assert.Equal(6, rules.EffectiveSameRankBurnLength(RuleSet.DefaultDeck(6)));
        Assert.Equal(4, rules.EffectiveSameRankBurnLength(RuleSet.DefaultDeck(3)));
        Assert.Equal(0, (RuleSet.Default with { SameRankBurnLength = 0 }).EffectiveSameRankBurnLength(RuleSet.DefaultDeck(3)));
    }

    // ---- whole matches -----------------------------------------------------------------------

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void MatchesRunUntilOnePlayerIsLeft(int players)
    {
        for (int seed = 0; seed < 40; seed++)
        {
            var match = Simulation.PlayOutMatch(players, seed, onStep: (m, action, _) =>
            {
                var state = m.Engine!.State;
                // The eliminated never act, never hold cards, and the cards never go missing.
                Assert.DoesNotContain(action.Seat, m.Eliminated);
                Assert.All(m.Eliminated, s => Assert.Equal(0, state.Players[s].CardsLeft));
                Assert.Equal(state.Deck.Size, state.TotalCards);
            });

            Assert.True(match.IsOver);
            Assert.Equal(players - 1, match.Round);
            Assert.Equal(players - 1, match.Eliminated.Count);
            Assert.Equal(players - 1, match.Eliminated.Distinct().Count());
            Assert.DoesNotContain(match.Winner!.Value, match.Eliminated);
            Assert.Equal(players, match.Standings.Distinct().Count());
        }
    }

    [Fact]
    public void EachRoundUsesTheStandardDeckForThePlayersLeft()
    {
        var sizes = new List<int>();
        var rounds = new HashSet<int>();
        Simulation.PlayOutMatch(6, seed: 11, onStep: (m, _, _) =>
        {
            if (rounds.Add(m.Round))
                sizes.Add(m.Engine!.State.Deck.Size);
        });

        // 6, 5, 4, 3, 2 players left.
        Assert.Equal(new[] { 80, 76, 66, 52, 52 }, sizes.ToArray());
    }

    [Fact]
    public void RaisedDeckIsUsedForTheFirstRoundOnly()
    {
        var rules = RuleSet.Default.WithDeck(RuleSet.DefaultDeck(6));
        var match = new Match(3, seed: 2, rules);

        var first = match.StartNextRound(out var events);
        Assert.Equal(80, first.State.Deck.Size);
        Assert.Equal(new[] { 0, 1, 2 }, Assert.Single(events.OfType<RoundStarted>()).Alive);

        PlayOutRound(first);
        var ended = match.EndRound();
        var shot = Assert.Single(ended.OfType<PlayerEliminated>());
        Assert.Equal(first.State.Loser, shot.Seat);
        Assert.Equal(2, shot.PlayersLeft);
        Assert.Empty(ended.OfType<MatchOver>());

        var second = match.StartNextRound(out _);
        Assert.Equal(52, second.State.Deck.Size);
        Assert.True(second.State.Players[shot.Seat].IsEliminated);
    }

    [Fact]
    public void MatchOverNamesTheWinnerAndTheOrderPlayersWereShot()
    {
        var match = new Match(2, seed: 4);
        PlayOutRound(match.StartNextRound(out _));
        var ended = match.EndRound();

        var over = Assert.Single(ended.OfType<MatchOver>());
        Assert.True(match.IsOver);
        Assert.Equal(match.Winner, over.Winner);
        Assert.Equal(match.Eliminated, over.Eliminated);
        Assert.Throws<InvalidOperationException>(() => match.StartNextRound(out _));
    }

    [Fact]
    public void NextRoundCanOnlyStartOnceTheRoundHasEnded()
    {
        var match = new Match(3, seed: 4);
        var engine = match.StartNextRound(out _);
        Assert.Throws<InvalidOperationException>(() => match.StartNextRound(out _));
        Assert.Throws<InvalidOperationException>(() => match.EndRound());

        PlayOutRound(engine);
        Assert.True(match.RoundFinished);
        match.EndRound();
        Assert.False(match.RoundFinished);
    }

    [Fact]
    public void FirstRoundPlaysExactlyLikeAPlainGame()
    {
        var plain = Simulation.PlayOut(4, seed: 77);
        var match = new Match(4, seed: 77);
        var round = match.StartNextRound(out _);

        Assert.Equal(plain.State.Seed, round.State.Seed);
        Assert.Equal(
            GameEngine.Start(4, 77, null, out _).State.Players.Select(p => p.Hand.Select(c => c.Id).ToArray()),
            round.State.Players.Select(p => p.Hand.Select(c => c.Id).ToArray()));
    }

    private static void PlayOutRound(GameEngine engine)
    {
        var bots = engine.State.Players.Select(p => new Bots.SimpleBot(p.Seat)).ToArray();
        int guard = 0;
        while (engine.State.Phase != Phase.Finished)
        {
            Assert.True(++guard < 100_000);
            int seat = engine.State.Phase == Phase.ChoosingFaceUp
                ? engine.State.Players.First(p => !p.HasChosenFaceUp).Seat
                : engine.State.CurrentSeat;
            engine.Apply(bots[seat].ChooseAction(engine.ViewFor(seat)));
        }
    }
}
