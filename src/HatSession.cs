namespace SlayTheNoob;

/// One session per combat or rest site. Never accumulate damage here. The meter owns the run history.
internal sealed class HatSession
{
    private ulong? _preview;
    private ulong? _live;

    public bool Previewing => _preview.HasValue;
    public ulong? Wearer => _preview ?? _live;

    public void Update(IReadOnlyList<ulong> roster, IReadOnlyDictionary<ulong, decimal>? totals)
    {
        if (_preview.HasValue && !roster.Contains(_preview.Value)) _preview = null;
        _live = HatRule.Pick(roster, totals);
    }

    // Only the explicit preview shortcut can show a hat without a confirmed score.
    public void PreviewNext(IReadOnlyList<ulong> roster)
    {
        for (int i = 0; i < roster.Count; i++)
        {
            if (_preview is null || (i > 0 && roster[i - 1] == _preview))
            {
                _preview = roster[i];
                return;
            }
        }
        _preview = null;
    }
}
