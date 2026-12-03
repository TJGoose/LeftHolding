namespace LeftHolding.Core;

public static class Moves
{
    /// <summary>
    /// Every legal action for the viewing seat during the playing phase, derived only from
    /// what that seat can see. Empty when it isn't their turn.
    /// </summary>
    public static IReadOnlyList<GameAction> Legal(PlayerView view)
    {
        var result = new List<GameAction>();
        if (!view.IsMyTurn)
            return result;

        var source = view.ActiveSource;
        if (source is null)
            return result;

        if (source == CardSource.FaceDown)
        {
            for (int i = 0; i < view.FaceDownCount; i++)
                result.Add(new PlayFaceDown(view.Seat, i));
            return result;
        }

        var cards = source == CardSource.Hand ? view.Hand : view.FaceUp;
        foreach (var group in cards.GroupBy(c => (c.Rank, c.Power)))
        {
            var same = group.ToList();
            if (!PlayRules.CanPlayOn(same[0], view.PileValue))
                continue;
            for (int k = 1; k <= same.Count; k++)
                result.Add(new PlayCards(view.Seat, same.Take(k).Select(c => c.Id).ToArray()));
        }

        bool anyPlay = result.Count > 0;
        if (view.PlayPile.Count > 0 && (!anyPlay || view.Rules.AllowVoluntaryPickup))
            result.Add(new PickUpPile(view.Seat));

        return result;
    }
}
