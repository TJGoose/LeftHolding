namespace LeftHolding.Core.Bots;

/// <summary>
/// Baseline bot: plays its lowest legal number (all copies), saves power cards,
/// burns when the pile is big. Good enough for testing and balancing.
/// </summary>
public sealed class SimpleBot : IBot
{
    private const int BigPile = 6;
    private readonly Random _rng;

    public SimpleBot(int seed) => _rng = new Random(seed);

    public GameAction ChooseAction(PlayerView view)
    {
        if (view.Phase == Phase.ChoosingFaceUp)
        {
            // Strongest cards face-up: power cards first, then highest numbers.
            var chosen = view.Hand
                .OrderByDescending(Strength)
                .Take(view.Rules.FaceUpCount)
                .Select(c => c.Id)
                .ToArray();
            return new ChooseFaceUp(view.Seat, chosen);
        }

        var source = view.ActiveSource;
        if (source == CardSource.FaceDown)
            return new PlayFaceDown(view.Seat, _rng.Next(view.FaceDownCount));

        var cards = source == CardSource.Hand ? view.Hand : view.FaceUp;

        var numbers = cards
            .Where(c => c.Rank is { } rank && rank >= view.PileValue)
            .OrderBy(c => c.Rank)
            .ToList();
        if (numbers.Count > 0)
        {
            int lowest = numbers[0].Rank!.Value;
            return new PlayCards(view.Seat, numbers.Where(c => c.Rank == lowest).Select(c => c.Id).ToArray());
        }

        var powers = cards.Where(c => c.IsPower).ToList();
        if (powers.Count > 0)
        {
            var preference = view.PlayPile.Count >= BigPile
                ? new[] { PowerKind.Burn, PowerKind.Reset, PowerKind.SeeThrough, PowerKind.Reverse }
                : new[] { PowerKind.Reset, PowerKind.SeeThrough, PowerKind.Reverse, PowerKind.Burn };

            foreach (var kind in preference)
            {
                var card = powers.FirstOrDefault(c => c.Power == kind);
                if (card is not null)
                    return new PlayCards(view.Seat, new[] { card.Id });
            }
        }

        return new PickUpPile(view.Seat);
    }

    private static int Strength(Card card) => card.IsPower ? 100 : card.Rank!.Value;
}
