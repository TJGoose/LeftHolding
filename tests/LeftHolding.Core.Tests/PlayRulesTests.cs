namespace LeftHolding.Core.Tests;

public class PlayRulesTests
{
    [Fact]
    public void EmptyPileHasValueZero() =>
        Assert.Equal(0, PlayRules.PileValue(Array.Empty<Card>()));

    [Fact]
    public void SeeThroughAndReverseAreTransparent()
    {
        var pile = new[] { N(6), P(PowerKind.SeeThrough), P(PowerKind.Reverse), P(PowerKind.SeeThrough) };
        Assert.Equal(6, PlayRules.PileValue(pile));
    }

    [Fact]
    public void ResetMakesValueZero()
    {
        var pile = new[] { N(9), P(PowerKind.Reset) };
        Assert.Equal(0, PlayRules.PileValue(pile));
    }

    [Fact]
    public void SeeThroughOnResetStaysZero()
    {
        var pile = new[] { N(9), P(PowerKind.Reset), P(PowerKind.SeeThrough) };
        Assert.Equal(0, PlayRules.PileValue(pile));
    }

    [Fact]
    public void EqualOrHigherNumbersArePlayable()
    {
        Assert.True(PlayRules.CanPlayOn(N(5), 5));
        Assert.True(PlayRules.CanPlayOn(N(7), 5));
        Assert.False(PlayRules.CanPlayOn(N(4), 5));
    }

    [Theory]
    [InlineData(PowerKind.Reset)]
    [InlineData(PowerKind.SeeThrough)]
    [InlineData(PowerKind.Reverse)]
    [InlineData(PowerKind.Burn)]
    public void PowerCardsArePlayableOnAnything(PowerKind power) =>
        Assert.True(PlayRules.CanPlayOn(P(power), 10));

    [Fact]
    public void FourOfAKindNeedsFourMatchingOnTop()
    {
        Assert.True(PlayRules.IsFourOfAKind(new[] { N(2), N(4), N(4), N(4), N(4) }));
        Assert.False(PlayRules.IsFourOfAKind(new[] { N(4), N(4), N(4) }));
        Assert.False(PlayRules.IsFourOfAKind(new[] { N(4), N(4), P(PowerKind.SeeThrough), N(4), N(4) }));
    }
}
