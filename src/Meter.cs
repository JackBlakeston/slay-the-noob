using CombatStats;

namespace SlayTheNoob;

// The meter includes the active fight in RunTotals and seeds zero rows on combat start.
// Its version counter changes on writes. Avoid rebuilding its detailed breakdown every frame.
internal static class Meter
{
    private static object? _source;
    private static int _version;
    private static readonly Dictionary<ulong, decimal> Scores = new();
    public static void Reset()
    {
        _source = null;
        Scores.Clear();
    }

    public static IReadOnlyDictionary<ulong,decimal>? Read()
    {
        var current = Tracker.CurrentCombat;
        if (current == null || !Tracker.FightInProgress)
        {
            Reset();
            return null;
        }
        return Totals(current);
    }

    public static IReadOnlyDictionary<ulong, decimal>? AtRest()
    {
        if (Tracker.Run is { } run) return Totals(run);
        Reset();
        return null;
    }

    private static IReadOnlyDictionary<ulong, decimal> Totals(object current)
    {
        int version = Tracker.Version;
        if (ReferenceEquals(current, _source) && _version == version) return Scores;
        var rows = Tracker.RunTotals();
        Scores.Clear();
        foreach (var row in rows)
            if (ulong.TryParse(row.Key, out ulong id)) Scores[id] = row.Value.DamageDealt;
        _version = version;
        _source = current;
        return Scores;
    }
}
