namespace LeftHolding.Core.Tests;

public class EngineTests
{
    // ---- setup -------------------------------------------------------------------------------

    [Theory]
    [InlineData(2, 52)]
    [InlineData(3, 52)]
    [InlineData(4, 66)]
    [InlineData(5, 76)]
    [InlineData(6, 80)]
    public void StartDealsNineCardsEachFromScaledDeck(int players, int deckSize)
    {
        var engine = GameEngine.Start(players, seed: 42, rules: null, out var events);

        Assert.Equal(Phase.ChoosingFaceUp, engine.State.Phase);
        Assert.Equal(deckSize, engine.State.TotalCards);
        Assert.All(engine.State.Players, p =>
        {
            Assert.Equal(6, p.Hand.Count);
            Assert.Equal(3, p.FaceDown.Count);
        });
        Assert.Equal(deckSize - 9 * players, engine.State.DrawPile.Count);
        Assert.Equal(players, events.OfType<CardsDealt>().Count());
    }

    [Theory]
    [InlineData(2, new[] { 52, 66, 76, 80 })]
    [InlineData(3, new[] { 52, 66, 76, 80 })]
    [InlineData(4, new[] { 66, 76, 80 })]
    [InlineData(5, new[] { 76, 80 })]
    [InlineData(6, new[] { 80 })]
    public void DeckOptionsStartAtRecommendedAndOnlyGoUp(int players, int[] sizes)
    {
        var options = RuleSet.DeckOptions(players);

        Assert.Equal(sizes, options.Select(d => d.Size).ToArray());
        Assert.Equal(RuleSet.DefaultDeck(players), options[0]);
    }

    [Fact]
    public void LargerDeckCanBeChosen()
    {
        var rules = RuleSet.Default.WithDeck(RuleSet.DefaultDeck(6));

        var engine = GameEngine.Start(3, seed: 5, rules, out _);

        Assert.Equal(80, engine.State.TotalCards);
        Assert.Equal(80 - 27, engine.State.DrawPile.Count);
    }

    [Fact]
    public void PlayStartsOnceEveryoneHasChosenFaceUp()
    {
        var engine = GameEngine.Start(2, seed: 7, rules: null, out _);

        var first = engine.State.Players[0];
        engine.Apply(new ChooseFaceUp(0, first.Hand.Take(3).Select(c => c.Id).ToArray()));
        Assert.Equal(Phase.ChoosingFaceUp, engine.State.Phase);
        Assert.Equal(3, first.FaceUp.Count);
        Assert.Equal(3, first.Hand.Count);

        var second = engine.State.Players[1];
        var events = engine.Apply(new ChooseFaceUp(1, second.Hand.Take(3).Select(c => c.Id).ToArray()));
        Assert.Equal(Phase.Playing, engine.State.Phase);
        Assert.Contains(events, e => e is PlayStarted);
    }

    [Fact]
    public void ChoosingWrongNumberOfFaceUpCardsIsRejected()
    {
        var engine = GameEngine.Start(2, seed: 7, rules: null, out _);
        var ids = engine.State.Players[0].Hand.Take(2).Select(c => c.Id).ToArray();
        Assert.NotNull(engine.Validate(new ChooseFaceUp(0, ids)));
    }

    // ---- basic play --------------------------------------------------------------------------

    [Fact]
    public void CannotPlayLowerCard()
    {
        var five = N(5);
        var t = new Table(2).Hand(0, five).Hand(1, N(3)).Pile(N(7));
        Assert.NotNull(t.Check(0, five));
    }

    [Fact]
    public void CannotPlayOutOfTurn()
    {
        var nine = N(9);
        var t = new Table(2).Hand(0, N(3)).Hand(1, nine);
        Assert.NotNull(t.Check(1, nine));
    }

    [Fact]
    public void SeveralCardsOfSameRankCanBePlayedTogether()
    {
        var a = N(6);
        var b = N(6);
        var t = new Table(2).Hand(0, a, b, N(9)).Hand(1, N(3));

        t.Play(0, a, b);

        Assert.Equal(2, t.State.PlayPile.Count);
        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void MixedCardsCannotBePlayedTogether()
    {
        var six = N(6);
        var seven = N(7);
        var t = new Table(2).Hand(0, six, seven).Hand(1, N(3));
        Assert.NotNull(t.Check(0, six, seven));
    }

    [Fact]
    public void HandRefillsFromDrawPile()
    {
        var play = N(5);
        var t = new Table(2).Hand(0, play, N(6), N(7)).Hand(1, N(3)).Draw(N(1), N(2));

        var events = t.Play(0, play);

        Assert.Equal(3, t.State.Players[0].Hand.Count);
        Assert.Single(t.State.DrawPile);
        Assert.Contains(events, e => e is CardsDrawn { Count: 1 });
    }

    // ---- picking up ----------------------------------------------------------------------------

    [Fact]
    public void MustPickUpWhenNothingIsPlayable()
    {
        var t = new Table(2).Hand(0, N(2), N(3)).Hand(1, N(4)).Pile(N(8), N(9));

        Assert.Null(t.Engine.Validate(new PickUpPile(0)));
        t.Engine.Apply(new PickUpPile(0));

        Assert.Equal(4, t.State.Players[0].Hand.Count);
        Assert.Empty(t.State.PlayPile);
        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void CannotPickUpWhenAPlayIsAvailable()
    {
        var t = new Table(2).Hand(0, N(9)).Hand(1, N(4)).Pile(N(8));
        Assert.NotNull(t.Engine.Validate(new PickUpPile(0)));
    }

    [Fact]
    public void VoluntaryPickupCanBeEnabled()
    {
        var rules = RuleSet.Default with { AllowVoluntaryPickup = true };
        var t = new Table(2, rules).Hand(0, N(9)).Hand(1, N(4)).Pile(N(8));
        Assert.Null(t.Engine.Validate(new PickUpPile(0)));
    }

    // ---- power cards ---------------------------------------------------------------------------

    [Fact]
    public void BurnClearsPileAndGivesAnotherTurn()
    {
        var burn = P(PowerKind.Burn);
        var t = new Table(3).Hand(0, burn, N(3)).Hand(1, N(4)).Hand(2, N(5)).Pile(N(9), N(10));

        var events = t.Play(0, burn);

        Assert.Empty(t.State.PlayPile);
        Assert.Equal(3, t.State.BurnPile.Count);
        Assert.Equal(0, t.State.CurrentSeat);
        Assert.Contains(events, e => e is PileBurned { Reason: BurnReason.BurnCard });
        Assert.Contains(events, e => e is ExtraTurn { Seat: 0 });
    }

    [Fact]
    public void BurnCanPassTheTurnInstead()
    {
        var rules = RuleSet.Default with { BurnGivesAnotherTurn = false };
        var burn = P(PowerKind.Burn);
        var t = new Table(3, rules).Hand(0, burn, N(3)).Hand(1, N(4)).Hand(2, N(5)).Pile(N(9));

        t.Play(0, burn);

        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void FourOfAKindAcrossPlayersBurnsWithFourCopyDeck()
    {
        var four = N(4);
        var t = new Table(3).Hand(0, four, N(9)).Hand(1, N(4)).Hand(2, N(5)).Pile(N(4), N(4), N(4));

        var events = t.Play(0, four);

        Assert.Empty(t.State.PlayPile);
        Assert.Equal(0, t.State.CurrentSeat);
        Assert.Contains(events, e => e is PileBurned { Reason: BurnReason.SameRankRun, Count: 4, RunLength: 4 });
    }

    [Fact]
    public void BurnRunDefaultsToCopiesPerRank()
    {
        // 4 players: 66-card deck with 5 copies per rank, so four in a row isn't enough.
        var four = N(4);
        var t = new Table(4).Hand(0, four, N(9)).Hand(1, N(4)).Hand(2, N(5)).Hand(3, N(6)).Pile(N(4), N(4), N(4));

        t.Play(0, four);

        Assert.Equal(5, t.State.SameRankBurnLength);
        Assert.Equal(4, t.State.PlayPile.Count);
        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void FiveInARowBurnsWithFiveCopyDeck()
    {
        var four = N(4);
        var t = new Table(4).Hand(0, four, N(9)).Hand(1, N(4)).Hand(2, N(5)).Hand(3, N(6)).Pile(N(4), N(4), N(4), N(4));

        var events = t.Play(0, four);

        Assert.Empty(t.State.PlayPile);
        Assert.Contains(events, e => e is PileBurned { Reason: BurnReason.SameRankRun, RunLength: 5 });
    }

    [Fact]
    public void BurnRunCanBeShortened()
    {
        // 4 players normally need five in a row; set to four.
        var rules = RuleSet.Default with { SameRankBurnLength = 4 };
        var four = N(4);
        var t = new Table(4, rules).Hand(0, four, N(9)).Hand(1, N(4)).Hand(2, N(5)).Hand(3, N(6)).Pile(N(4), N(4), N(4));

        t.Play(0, four);

        Assert.Empty(t.State.PlayPile);
    }

    [Fact]
    public void BurnRunCanBeTurnedOff()
    {
        var rules = RuleSet.Default with { SameRankBurnLength = 0 };
        var four = N(4);
        var t = new Table(3, rules).Hand(0, four, N(9)).Hand(1, N(4)).Hand(2, N(5)).Pile(N(4), N(4), N(4));

        t.Play(0, four);

        Assert.Equal(4, t.State.PlayPile.Count);
    }

    [Fact]
    public void ResetLetsAnythingFollow()
    {
        var reset = P(PowerKind.Reset);
        var low = N(1);
        var t = new Table(2).Hand(0, reset, N(9)).Hand(1, low, N(2)).Pile(N(10));

        t.Play(0, reset);

        Assert.Null(t.Check(1, low));
    }

    [Fact]
    public void SeeThroughPassesTurnAndKeepsValue()
    {
        var see = P(PowerKind.SeeThrough);
        var t = new Table(3).Hand(0, see, N(1)).Hand(1, N(4)).Hand(2, N(5)).Pile(N(8));

        t.Play(0, see);

        Assert.Equal(1, t.State.CurrentSeat);
        Assert.Equal(8, t.State.PileValue);
    }

    [Fact]
    public void ReverseFlipsDirectionWithThreeOrMorePlayers()
    {
        var reverse = P(PowerKind.Reverse);
        var t = new Table(3).Hand(0, reverse, N(1)).Hand(1, N(4)).Hand(2, N(5));

        var events = t.Play(0, reverse);

        Assert.Equal(-1, t.State.Direction);
        Assert.Equal(2, t.State.CurrentSeat);
        Assert.Contains(events, e => e is DirectionReversed);
    }

    [Fact]
    public void TwoReversesTogetherCancelOut()
    {
        var r1 = P(PowerKind.Reverse);
        var r2 = P(PowerKind.Reverse);
        var t = new Table(3).Hand(0, r1, r2, N(1)).Hand(1, N(4)).Hand(2, N(5));

        t.Play(0, r1, r2);

        Assert.Equal(1, t.State.Direction);
        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void ReverseWithTwoPlayersMeansPlayAgain()
    {
        var reverse = P(PowerKind.Reverse);
        var t = new Table(2).Hand(0, reverse, N(1)).Hand(1, N(4));

        t.Play(0, reverse);

        Assert.Equal(0, t.State.CurrentSeat);
    }

    [Fact]
    public void ReverseWithTwoPlayersCanBeANoOp()
    {
        var rules = RuleSet.Default with { TwoPlayerReverseRule = TwoPlayerReverse.NoEffect };
        var reverse = P(PowerKind.Reverse);
        var t = new Table(2, rules).Hand(0, reverse, N(1)).Hand(1, N(4));

        t.Play(0, reverse);

        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void ReverseCountsAsTwoPlayerOnceOthersAreOut()
    {
        var reverse = P(PowerKind.Reverse);
        var t = new Table(3).Hand(0, reverse, N(1)).Hand(1, N(4)).Hand(2, N(5));
        t.State.PlayersList[2].HandList.Clear();
        t.State.PlayersList[2].IsOut = true;

        t.Play(0, reverse);

        Assert.Equal(0, t.State.CurrentSeat);
        Assert.Equal(1, t.State.Direction);
    }

    // ---- face-up / face-down -----------------------------------------------------------------

    [Fact]
    public void FaceUpCardsOnlyPlayableOnceHandIsEmpty()
    {
        var up = N(8);
        var t = new Table(2).Hand(0, N(2)).FaceUp(0, up).Hand(1, N(3));
        Assert.NotNull(t.Check(0, up));

        var t2 = new Table(2).FaceUp(0, up, N(9)).Hand(1, N(3));
        Assert.Null(t2.Check(0, up));
    }

    [Fact]
    public void FaceDownOnlyOnceHandAndFaceUpAreEmpty()
    {
        var t = new Table(2).FaceUp(0, N(2)).FaceDown(0, N(5)).Hand(1, N(3));
        Assert.NotNull(t.Engine.Validate(new PlayFaceDown(0, 0)));

        var t2 = new Table(2).FaceDown(0, N(5), N(6)).Hand(1, N(3));
        Assert.Null(t2.Engine.Validate(new PlayFaceDown(0, 0)));
    }

    [Fact]
    public void SuccessfulFaceDownFlipGoesOnThePile()
    {
        var flip = N(9);
        var t = new Table(2).FaceDown(0, flip, N(1)).Hand(1, N(3)).Pile(N(5));

        var events = t.Engine.Apply(new PlayFaceDown(0, 0));

        Assert.Equal(flip, t.State.PlayPile.Last());
        Assert.Contains(events, e => e is FaceDownRevealed);
        Assert.Contains(events, e => e is CardsPlayed { From: CardSource.FaceDown });
    }

    [Fact]
    public void FailedFaceDownFlipPicksUpPileAndCard()
    {
        var flip = N(2);
        var t = new Table(2).FaceDown(0, flip, N(1)).Hand(1, N(3)).Pile(N(5), N(7));

        t.Engine.Apply(new PlayFaceDown(0, 0));

        var hand = t.State.Players[0].Hand;
        Assert.Equal(3, hand.Count);
        Assert.Contains(flip, hand);
        Assert.Empty(t.State.PlayPile);
        Assert.Equal(1, t.State.CurrentSeat);
    }

    // ---- finishing ---------------------------------------------------------------------------

    [Fact]
    public void LastPlayerHoldingCardsLoses()
    {
        var last = N(9);
        var t = new Table(2).FaceDown(0).Hand(0, last).Hand(1, N(3));

        var events = t.Play(0, last);

        Assert.Equal(Phase.Finished, t.State.Phase);
        Assert.Equal(1, t.State.Loser);
        Assert.Equal(new[] { 0 }, t.State.FinishOrder.ToArray());
        Assert.Contains(events, e => e is GameOver { Loser: 1, Stalled: false });
    }

    [Fact]
    public void FinishedPlayersAreSkipped()
    {
        var last = N(9);
        var t = new Table(3).Hand(0, last).Hand(1, N(10), N(10)).Hand(2, N(10));

        t.Play(0, last);

        Assert.True(t.State.Players[0].IsOut);
        Assert.Equal(1, t.State.CurrentSeat);
        Assert.Equal(Phase.Playing, t.State.Phase);
    }

    [Fact]
    public void BurningYourLastCardStillFinishesYou()
    {
        var burn = P(PowerKind.Burn);
        var t = new Table(3).Hand(0, burn).Hand(1, N(4)).Hand(2, N(5)).Pile(N(9));

        t.Play(0, burn);

        Assert.True(t.State.Players[0].IsOut);
        Assert.Equal(1, t.State.CurrentSeat);
    }

    [Fact]
    public void TurnLimitEndsGameAndRanksByCardsLeft()
    {
        var rules = RuleSet.Default with { MaxTurns = 0 };
        var t = new Table(3, rules).Hand(0, N(2), N(3)).Hand(1, N(4), N(4), N(4)).Hand(2, N(9)).Pile(N(10));

        var events = t.Engine.Apply(new PickUpPile(0));

        Assert.Equal(Phase.Finished, t.State.Phase);
        Assert.Contains(events, e => e is GameOver { Stalled: true });
        Assert.Equal(new[] { 2, 0 }, t.State.FinishOrder.ToArray());
        Assert.Equal(1, t.State.Loser);
    }

    // ---- hidden information ------------------------------------------------------------------

    [Fact]
    public void ViewHidesOtherHandsAndAllFaceDownCards()
    {
        var t = new Table(2).Hand(0, N(1), N(2)).FaceDown(0, N(3)).Hand(1, N(4), N(5), N(6)).FaceUp(1, N(7));

        var view = t.Engine.ViewFor(0);

        Assert.Equal(2, view.Hand.Count);
        Assert.Equal(1, view.FaceDownCount);
        Assert.Equal(3, view.Seats[1].HandCount);
        Assert.Single(view.Seats[1].FaceUp);
    }

    [Fact]
    public void DrawnCardsAreRedactedForOtherSeats()
    {
        var drawn = new CardsDrawn(1, 2, new[] { N(1), N(2) });

        Assert.NotNull(((CardsDrawn)drawn.RedactFor(1)).Cards);
        Assert.Null(((CardsDrawn)drawn.RedactFor(0)).Cards);
    }
}
