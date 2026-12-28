using CampaignCore;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
int passed = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
    passed++;
}
var keys = new[] { "A|B: 50%", "Visitors" };
var layout = new MapLayout { BaseSquad = "standard" };
var boss = new MapLayoutNode { Type = "Boss", Layer = 1, Team = keys[1] };
var match = new MapLayoutNode { Outgoing = { boss.Id } };
layout.Nodes.AddRange(new[] { match, boss });
var legacy = layout.Serialize();
Check(MapLayout.Parse(legacy).Serialize() == legacy, "Fixed opponent round-trip");
match.OpponentPool.Add(keys[0], 12.5m);
match.OpponentPool.Add(keys[1], 87.5m);
var draft = layout.Serialize();
var parsed = MapLayout.Parse(draft);
Check(parsed.Validate(keys).Count == 0 && parsed.Nodes[0].OpponentPool[keys[0]] == 12.5m, "Escaped IDs and decimal percentages");
foreach (var value in new[] { 0m, 12.4m, 12.6m, -1m, 101m })
{
    match.OpponentPool[keys[0]] = value;
    Check(layout.Validate(keys).Count > 0, "Reject invalid odds " + value);
}
match.OpponentPool[keys[0]] = 12.5m;
Check(layout.Validate(keys.Skip(1)).Count > 0, "Missing opponent");
match.Team = keys[0];
Check(layout.Validate(keys).Count > 0, "Conflicting fixed assignment");
match.Team = "";
match.Type = "Coach";
Check(layout.Validate(keys).Count > 0, "Wrong node type");
foreach (var roll in new[] { 0m, 12.499m, 12.5m, 99.999m })
{
    var run = MapLayout.Parse(draft);
    int calls = 0;
    run.ResolveOpponentPools(() => { calls++; return roll; });
    var resumed = MapLayout.Parse(run.Serialize());
    resumed.ResolveOpponentPools(() => throw new Exception("Rerolled on Continue"));
    Check(calls == 1 && resumed.Nodes[0].Team == keys[roll < 12.5m ? 0 : 1] && resumed.Nodes[1].Team == keys[1], "Saved selection at " + roll);
}
boss.Team = "";
boss.OpponentPool.Add(keys[0], 100);
match.Type = "Elite";
Check(layout.Validate(keys).Count == 0, "Match and boss pools on same route");
layout.ResolveOpponentPools(() => 70m);
Check(boss.Team == keys[0] && match.Team == keys[1], "Independent rolls");
Console.WriteLine($"{passed} checks passed.");
