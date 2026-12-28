namespace SlayTheNoob;

/// Scores are cumulative damage for this run, including the current fight.
/// A missing row is unknown. A player with zero confirmed damage is eligible.
public static class HatRule
{
    public static ulong? Pick(IReadOnlyList<ulong> roster, IReadOnlyDictionary<ulong, decimal>? totals)
    {
        if (roster.Count < 2 || totals is null) return null;
        ulong? lowest = null;
        decimal min = decimal.MaxValue;
        bool tie = false;
        for (int i = 0; i < roster.Count; ++i)
        {
            ulong id = roster[i];
            for (int j = 0; j < i; ++j)
                if (roster[j] == id) return null;
            if (!totals.TryGetValue(id, out decimal amount) || amount < 0) return null;
            if (lowest is null || amount < min)
            {
                lowest = id;
                min = amount;
                tie = false;
            }
            else if (amount == min) tie = true;
        }
        return tie ? null : lowest;
    }
}
