using LeftHolding.Core.Bots;

namespace LeftHolding.Core.Tests;

/// <summary>Bot-vs-bot soak tests: catch rule bugs that only show up across whole games.</summary>
public class SimulationTests
{
    private const int GamesPerCount = 200;

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void GamesFinishAndNeverLoseCards(int players)
    {
        int stalled = 0;
        for (int seed = 0; seed < GamesPerCount; seed++)
        {
            int expected = RuleSet.Default.DeckFor(players).Size;
            var engine = Simulation.PlayOut(players, seed, onStep: (e, _, _) =>
                Assert.Equal(expected, e.State.TotalCards));

            Assert.Equal(Phase.Finished, engine.State.Phase);
            Assert.NotNull(engine.State.Loser);
            Assert.Equal(players - 1, engine.State.FinishOrder.Count);
            Assert.DoesNotContain(engine.State.Loser!.Value, engine.State.FinishOrder);
            if (engine.State.TurnCount > engine.Rules.MaxTurns)
                stalled++;
        }

        Assert.True(stalled < GamesPerCount / 50, $"{stalled} of {GamesPerCount} games hit the turn limit.");
    }

    [Fact]
    public void SameSeedGivesSameGame()
    {
        var a = Simulation.PlayOut(4, seed: 123);
        var b = Simulation.PlayOut(4, seed: 123);

        Assert.Equal(a.State.FinishOrder.ToArray(), b.State.FinishOrder.ToArray());
        Assert.Equal(a.State.Loser, b.State.Loser);
        Assert.Equal(a.State.TurnCount, b.State.TurnCount);
    }

    [Fact]
    public void EveryLegalMoveValidatesAndBotsOnlyPickLegalMoves()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            Simulation.PlayOut(3, seed, onStep: (engine, _, _) =>
            {
                if (engine.State.Phase != Phase.Playing)
                    return;

                int seat = engine.State.CurrentSeat;
                var view = engine.ViewFor(seat);
                var legal = Moves.Legal(view);

                Assert.NotEmpty(legal);
                Assert.All(legal, action => Assert.Null(engine.Validate(action)));
                Assert.Null(engine.Validate(new SimpleBot(seed).ChooseAction(view)));
            });
        }
    }
}
