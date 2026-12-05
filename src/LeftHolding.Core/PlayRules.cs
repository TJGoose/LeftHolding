namespace LeftHolding.Core;

/// <summary>Stateless rule helpers shared by the engine, views, bots and UI.</summary>
public static class PlayRules
{
    /// <summary>
    /// The value a card must equal or beat. Reads down from the top of the pile:
    /// See-through and Reverse are transparent, Reset counts as 0, an empty pile is 0.
    /// </summary>
    public static int PileValue(IReadOnlyList<Card> pile)
    {
        for (int i = pile.Count - 1; i >= 0; i--)
        {
            var card = pile[i];
            if (card.Rank is { } rank)
                return rank;
            if (card.Power == PowerKind.Reset)
                return 0;
            // SeeThrough / Reverse: look further down. Burn never stays on the pile.
        }

        return 0;
    }

    public static bool CanPlayOn(Card card, int pileValue) =>
        card.IsPower || card.Rank!.Value >= pileValue;

    /// <summary>True when the top <paramref name="length"/> cards are number cards of the same rank.</summary>
    public static bool IsSameRankRun(IReadOnlyList<Card> pile, int length)
    {
        if (length < 1 || pile.Count < length)
            return false;

        var top = pile[pile.Count - 1];
        if (top.Rank is null)
            return false;

        for (int i = 2; i <= length; i++)
        {
            if (pile[pile.Count - i].Rank != top.Rank)
                return false;
        }

        return true;
    }
}
