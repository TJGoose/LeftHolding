namespace LeftHolding.Core;

public static class Deck
{
    /// <summary>Builds an unshuffled deck. Card ids are 0..Size-1.</summary>
    public static List<Card> Build(DeckSpec spec)
    {
        var cards = new List<Card>(spec.Size);
        int id = 0;
        for (int rank = 1; rank <= spec.Ranks; rank++)
        {
            for (int c = 0; c < spec.CopiesPerRank; c++)
                cards.Add(Card.Number(id++, rank));
        }

        foreach (var power in Enum.GetValues<PowerKind>())
        {
            for (int c = 0; c < spec.EachPower; c++)
                cards.Add(Card.OfPower(id++, power));
        }

        return cards;
    }

    /// <summary>Fisher-Yates shuffle using the given RNG (keeps games reproducible from a seed).</summary>
    public static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
