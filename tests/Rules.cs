using SlayTheNoob;

int checks = 0;
void Check(ulong? expected, ulong? actual, string label)
{
    if (expected != actual) throw new Exception($"{label}: expected {expected}, got {actual}");
    checks++;
}

ulong[] duo = [0, ulong.MaxValue];
var scores = new Dictionary<ulong, decimal> { [0] = 0, [ulong.MaxValue] = 0 };
var hat = new HatSession();
hat.Update(duo, scores);
Check(null, hat.Wearer, "no damage");
scores[0] = 5;
hat.Update(duo, scores);
Check(ulong.MaxValue, hat.Wearer, "confirmed zero is a score");
scores[ulong.MaxValue] = 6;
hat.Update(duo, scores);
Check(0, hat.Wearer, "live handover");
hat.Update(duo.Reverse().ToArray(), scores);
Check(0, hat.Wearer, "net ID survives reordered rows");
scores[0] = 6;
hat.Update(duo, scores);
Check(null, hat.Wearer, "tie clears previous hat");
scores[0] = 77.5m;
scores[ulong.MaxValue] = 77.25m;
var resumed = new HatSession();
resumed.Update(duo, scores);
Check(ulong.MaxValue, resumed.Wearer, "resumed cumulative totals, no rounding");
scores[123] = 0;
Check(ulong.MaxValue, HatRule.Pick(duo,scores), "departed player ignored");
Check(null, HatRule.Pick([0,0,123],scores), "duplicate roster ID");
Check(null, HatRule.Pick([0],scores), "solo");
Check(null, HatRule.Pick([],scores), "outside combat");
Check(null, HatRule.Pick([0,999],scores), "new player missing");
Check(null, HatRule.Pick(duo,null), "no meter data");
scores[0] = -1;
Check(null, HatRule.Pick(duo,scores), "invalid score");
scores[0] = decimal.MaxValue;
Check(ulong.MaxValue, HatRule.Pick(duo,scores), "large totals");
resumed.Update(duo,null);
Check(null, resumed.Wearer, "hide on data loss");
resumed.PreviewNext(duo);
Check(0, resumed.Wearer, "preview first");
resumed.PreviewNext(duo);
Check(ulong.MaxValue, resumed.Wearer, "preview second");
resumed.PreviewNext(duo);
Check(null, resumed.Wearer, "preview off");
resumed.PreviewNext(duo);
resumed.Update([1,2],null);
Check(null, resumed.Wearer, "preview target left");
Check(null, new HatSession().Wearer, "new combat resets preview");

int grids = 0;
for (int n=2; n<=6; n++)
{
    var ids = Enumerable.Range(0,n).Select(i => ((ulong)i<<56) + 77).ToArray();
    for (int mask=0; mask < (1<<(2*n)); ++mask)
    {
        var set = ids.Select((id,i)=>(id, val:(decimal)((mask>>(2*i)) & 3)))
            .ToDictionary(x=>x.id,x=>x.val);
        var bottom = ids.Where(id=>set[id] == set.Values.Min()).ToArray();
        ulong? expected = bottom.Length == 1 ? bottom.Single() : null;
        Check(expected, HatRule.Pick(ids,set), $"grid {n}/{mask}");
        grids++;
    }
}
Console.WriteLine($"PASS: {checks} checks ({grids} score combinations and {checks-grids} targeted cases).");
