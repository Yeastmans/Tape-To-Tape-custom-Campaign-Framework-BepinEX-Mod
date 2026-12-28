using EndlessMode;
using Tape2Tape.Hockey.UI;

var menu = new ChooseMetaMenu();
var first = new MetaTeamItem("first");
var locked = new MetaTeamItem("locked") { IsUnlocked = false };
var invalid = new MetaTeamItem("invalid") { Valid = false };
var hidden = new MetaTeamItem("hidden") { gameObject = new(false) };
var gateway = new MetaTeamItem("Custom_A");
var last = new MetaTeamItem("Custom_Z");
MetaTeamItem[] vanilla = { null, locked, first, invalid, hidden, new(""), new("missing") { Navigable = null } };
MetaTeamItem[] custom = { gateway, last };

void Check(string label, MetaTeamItem expected, bool open, bool only, MetaTeamItem[] native, MetaTeamItem[] campaign, int count, int index = 0)
{
    int calls = 0;
    var result = RandomSquad.Pick(menu, open, only, native, campaign, n =>
    {
        calls++;
        if (n != count) throw new Exception($"{label}: expected {count} candidates, got {n}");
        return index;
    });
    if (result != expected || calls != (count == 0 ? 0 : 1)) throw new Exception(label);
    Console.WriteLine("PASS " + label);
}

Check("base tab excludes gateway and ineligible tiles", first, false, false, vanilla, custom, 1);
Check("vanilla only", first, false, false, vanilla, [], 1);
Check("first custom tile becomes eligible on its page", gateway, true, false, vanilla, custom, 2);
Check("can pick offscreen custom tile", last, true, true, vanilla, custom, 2, 1);
Check("empty custom-only campaign cannot fall back to vanilla", null, false, true, vanilla, [], 0);
Check("all locked cannot fall back to custom", null, false, false, [locked], custom, 0);
Check("all locked cannot fall back to vanilla", null, true, false, vanilla, [locked], 0);

menu.m_MetaFinalTeamItem = new("Gauntlet");
Check("separate final squad", menu.m_MetaFinalTeamItem, false, false, vanilla, custom, 2, 1);
Check("final squad is not double counted", first, false, false, [first, menu.m_MetaFinalTeamItem], custom, 2);
Check("final squad is excluded from custom page", gateway, true, false, vanilla, custom, 2);
menu.m_MetaFinalTeamItem = locked;
Check("locked final squad is excluded", first, false, false, vanilla, custom, 1);

namespace Tape2Tape.Hockey.UI
{
    internal record Squad(string id);
    internal record Surface(bool activeInHierarchy);
    internal class MetaTeamItem(string id)
    {
        public Squad CurrentSquad = new(id);
        public Surface gameObject = new(true);
        public object Navigable = new();
        public bool IsUnlocked = true;
        public bool Valid = true;
    }
    internal class ChooseMetaMenu
    {
        public MetaTeamItem m_MetaFinalTeamItem;
        public bool IsValidMetaSelection(MetaTeamItem tile) => tile.Valid;
    }
}
