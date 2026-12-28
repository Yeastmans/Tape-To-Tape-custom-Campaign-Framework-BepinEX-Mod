using System;
using System.Collections.Generic;
using Tape2Tape.Hockey.UI;

namespace EndlessMode;

internal static class RandomSquad
{
    internal static MetaTeamItem Pick(ChooseMetaMenu menu, bool open, bool customOnly,
        IReadOnlyList<MetaTeamItem> vanilla, IReadOnlyList<MetaTeamItem> custom, Func<int, int> next)
    {
        // The gateway is active on the base page but belongs to the custom list.
        // A clipped tile in a ScrollRect is still active and should be eligible.
        if (customOnly && !open) return null;
        var eligible = new List<MetaTeamItem>();
        void Consider(MetaTeamItem tile)
        {
            if (tile == null || !tile.gameObject.activeInHierarchy || tile.Navigable == null
                || string.IsNullOrEmpty(tile.CurrentSquad?.id) || !tile.IsUnlocked
                || !menu.IsValidMetaSelection(tile)) return;
            eligible.Add(tile);
        }

        foreach (var tile in open ? custom : vanilla) Consider(tile);
        // Gauntlet has a separate slot in the native layout.
        if (!open && menu.m_MetaFinalTeamItem != null && !eligible.Contains(menu.m_MetaFinalTeamItem)
            && menu.m_MetaFinalTeamItem.CurrentSquad?.id?.StartsWith("Custom_", StringComparison.Ordinal) != true)
            Consider(menu.m_MetaFinalTeamItem);
        return eligible.Count == 0 ? null : eligible[next(eligible.Count)];
    }
}
