using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CampaignCore;
using CampaignCreator;

int checks = 0;
void Check(bool ok, string reason) { checks++; if (!ok) throw new Exception(reason); }
AppBuilder.Configure<CampaignCreator.App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
string root = Path.GetFullPath(Path.Combine(args[0], "pool-editor-" + Guid.NewGuid().ToString("N")));
string campaign = Path.Combine(root, "campaigns", "Pool checks");
Directory.CreateDirectory(Path.Combine(campaign, "map_layouts"));
File.WriteAllText(Path.Combine(campaign, "campaign.txt"), "Act Sequence = 1\n");
foreach (string name in new[] { "A", "B" })
{
    var team = Directory.CreateDirectory(Path.Combine(campaign, "teams", name));
    File.WriteAllText(Path.Combine(team.FullName, "team.txt"), "Team Name = Team " + name);
}
File.WriteAllText(Path.Combine(root, "_game_maps.txt"), "SQUAD 'Basic Squad' maps=1\nMAP index=0\nTEMPLATE 0\nLAYER 0\nNODE n=0 type=Elite pos=3.1,10 out=[0] group='' team='' gm=1 talents=1 relics=1\nLAYER 1\nNODE n=0 type=Boss pos=9.5,10 out=[] group='' team='' gm=1 talents=1 relics=1\n");
var map = new MapLayout { BaseSquad = "Basic Squad", Nodes = [new() { Id = "match", Type = "Elite", Team = "a", Outgoing = ["boss"] }, new() { Id = "boss", Type = "Boss", Layer = 1 }] };
MapNodePlacement.ArrangeLayers(map);
string path = Path.Combine(campaign, "map_layouts", "map-1.txt");
File.WriteAllText(path, map.Serialize());
var view = new MapEditorView(root, campaign);
var owner = new Window { Width = 1380, Height = 860, Content = view }; owner.Show();
void Pump() { Dispatcher.UIThread.RunJobs(); owner.UpdateLayout(); foreach (var w in owner.OwnedWindows) { w.UpdateLayout(); foreach (var child in w.OwnedWindows) child.UpdateLayout(); } }
void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(); }
T Find<T>(Window w, string name) where T : Control => w.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
Window Details(string id) { Click(owner.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Tag, id))); return owner.OwnedWindows.Single(); }
Window Pool(Window details) { Click(Find<Button>(details, "EditOpponentPool")); return details.OwnedWindows.Single(); }
MapLayoutNode Match() => view.CurrentLayout!.Nodes.Single(n => n.Id == "match");
Pump();
var dialog = Details("match");
var pool = Pool(dialog);
pool.Close(); Pump();
Check(Match().Team == "a" && Match().OpponentPool.Count == 0, "Cancel preserves fixed team");
foreach (string id in new[] { "match", "boss" })
{
    if (id == "boss") dialog = Details(id);
    pool = Pool(dialog);
    var apply = Find<Button>(pool, "ApplyOpponentPool");
    CheckBox Select(string key) => pool.GetVisualDescendants().OfType<CheckBox>().Single(c => Equals(c.Tag, key));
    TextBox Chance(string key) => pool.GetVisualDescendants().OfType<TextBox>().Single(c => Equals(c.Tag, key));
    Select("A").IsChecked = Select("B").IsChecked = true;
    Chance("A").Text = "62.5";
    foreach (var bad in new[] { "0", "-5", "37", "38", "abc", "" })
    {
        Chance("B").Text = bad; Pump(); Check(!apply.IsEnabled, "Invalid chance accepted: " + bad);
    }
    Chance("B").Text = "37.5"; Pump(); Check(apply.IsEnabled, "Exact total enables apply");
    Click(apply); dialog.Close(); Pump();
    var node = view.CurrentLayout!.Nodes.Single(n => n.Id == id);
    Check(node.Team == "" && node.OpponentPool["a"] == 62.5m, "Applied pool for " + id);
}
Check(view.AssignedOpponents["a"].Count == 2 && view.AssignedOpponents["B"].All(s => s.Contains("%")), "Assignment list shows each pool chance");
view.Undo(); Pump(); Check(view.CurrentLayout!.Nodes.Single(n => n.Id == "boss").OpponentPool.Count == 0, "Undo affects one node");
view.Redo(); Pump();
Check(view.TrySaveMap(out string error), "Map saves: " + error);
Check(MapLayout.Parse(File.ReadAllText(path)).Nodes.All(n => n.OpponentPool["B"] == 37.5m), "Saved pools reopen");
view.AssignTeam(view.MatchNodes().First(), "B"); Pump();
Check(Match().Team == "B" && Match().OpponentPool.Count == 0, "Fixed assignment replaces pool");
view.Undo(); Pump();
dialog = Details("match");
Find<ComboBox>(dialog, "NodeType").SelectedItem = "Coach"; Pump();
Check(Match().OpponentPool.Count == 0, "Converting to event clears pool");
dialog.Close(); view.Undo(); Pump();
dialog = Details("match");
Find<ComboBox>(dialog, "NodeTeam").SelectedIndex = 1; Pump();
Check(Match().Team == "A" && Match().OpponentPool.Count == 0, "Team picker replaces pool");
dialog.Close(); view.Undo(); Pump();
dialog = Details("match");
Find<ComboBox>(dialog, "NodeTeam").SelectedIndex = 0; Pump();
Check(Match().Team == "" && Match().OpponentPool.Count == 0, "Game choice clears pool");
dialog.Close(); view.Undo(); Pump();

string other = Directory.CreateDirectory(Path.Combine(root, "campaigns", "Other", "map_layouts")).FullName;
File.Copy(path, Path.Combine(other, "map-1.txt"));
Click(owner.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Import base-game map")));
dialog = owner.OwnedWindows.Single();
Find<ComboBox>(dialog, "ImportSource").SelectedIndex = 1; Pump();
Click(dialog.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Import map")));
Check(view.CurrentLayout!.Nodes.All(n => n.OpponentPool.Count == 0), "Custom import clears other campaign's teams");
view.Undo(); Pump();
Check(Match().OpponentPool.Count == 2, "Undo import restores pool");

Match().OpponentPool["Unknown"] = Match().OpponentPool["B"];
Match().OpponentPool.Remove("B");
Check(!view.TrySaveMap(out _), "Missing team blocks map save");
dialog = Details("match");
pool = Pool(dialog);
Check(!Find<Button>(pool, "ApplyOpponentPool").IsEnabled, "Missing team blocks apply");
pool.GetVisualDescendants().OfType<CheckBox>().Single(c => Equals(c.Tag, "Unknown")).IsChecked = false;
pool.GetVisualDescendants().OfType<TextBox>().Single(c => Equals(c.Tag, "A")).Text = "100";
Pump(); Click(Find<Button>(pool, "ApplyOpponentPool"));
Check(Match().OpponentPool.Count == 1 && Match().OpponentPool["A"] == 100m, "Missing team can be removed");
dialog.Close(); owner.Close();
Console.WriteLine($"{checks} opponent pool editor checks passed.");
