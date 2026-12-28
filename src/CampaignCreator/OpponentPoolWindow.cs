using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using CampaignCore;
using System.Globalization;

namespace CampaignCreator;

internal sealed class OpponentPoolWindow : Window
{
    public OpponentPoolWindow(MapLayoutNode node, IReadOnlyDictionary<string, string> teams)
    {
        Title = node.Type == "Boss" ? "Boss opponent pool" : "Match opponent pool";
        Width = 540; Height = 560; MinWidth = 390; MinHeight = 370;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = StudioTheme.Background;
        var rows = new StackPanel { Spacing = StudioTheme.SpaceSm };
        var summary = new TextBlock { Name = "OpponentPoolTotal", TextWrapping = TextWrapping.Wrap };
        var apply = new Button { Name = "ApplyOpponentPool", Content = "Apply pool", IsDefault = true };
        StudioTheme.Primary(apply);
        var inputs = new List<(string Key, CheckBox Selected, TextBox Chance)>();
        var draft = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        void Update()
        {
            draft.Clear();
            string? error = null;
            foreach (var (key, selected, chance) in inputs)
            {
                if (selected.IsChecked != true) continue;
                if (!teams.ContainsKey(key)) error = "Uncheck missing teams to continue.";
                else if ((!decimal.TryParse(chance.Text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out decimal value)
                        && !decimal.TryParse(chance.Text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
                        || value <= 0 || value > 100)
                    error = "Enter a percentage above 0 and up to 100 for each selected team.";
                else draft.Add(key, value);
            }
            decimal total = draft.Values.Sum();
            apply.IsEnabled = error == null && total == 100;
            summary.Text = error ?? $"Total {total}% / 100%" + (total == 100 ? "" : " · Adjust chances to total exactly 100%.");
            summary.Foreground = apply.IsEnabled ? Brush.Parse("#70DEA2") : Brush.Parse("#FFCB80");
        }
        foreach (string key in teams.Keys.Union(node.OpponentPool.Keys, StringComparer.OrdinalIgnoreCase))
        {
            bool included = node.OpponentPool.TryGetValue(key, out decimal percent);
            if (node.OpponentPool.Count == 0 && key.Equals(node.Team, StringComparison.OrdinalIgnoreCase))
            {
                included = true;
                percent = 100;
            }
            var selected = new CheckBox { Tag = key, IsChecked = included, Content = new TextBlock {
                Text = teams.GetValueOrDefault(key, "Missing team: " + key), TextWrapping = TextWrapping.Wrap } };
            ToolTip.SetTip(selected, key);
            var chance = new TextBox { Tag = key, Text = included ? percent.ToString(CultureInfo.CurrentCulture) : "",
                IsEnabled = included && teams.ContainsKey(key), HorizontalContentAlignment = HorizontalAlignment.Right };
            inputs.Add((key, selected, chance));
            selected.IsCheckedChanged += (_, _) =>
            {
                chance.IsEnabled = selected.IsChecked == true && teams.ContainsKey(key);
                Update();
            };
            chance.TextChanging += (_, _) => Update();
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,100,Auto"), ColumnSpacing = StudioTheme.SpaceSm };
            var unit = new TextBlock { Text = "%", VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(chance, 1); Grid.SetColumn(unit, 2);
            row.Children.Add(selected); row.Children.Add(chance); row.Children.Add(unit);
            rows.Children.Add(row);
        }
        if (teams.Count == 0) rows.Children.Add(new TextBlock { Text = "Create opponent teams in the campaign first.", TextWrapping = TextWrapping.Wrap });
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (_, _) => Close();
        apply.Click += (_, _) => { Update(); if (apply.IsEnabled) Close(new Dictionary<string, decimal>(draft, StringComparer.OrdinalIgnoreCase)); };
        var layout = new DockPanel { Margin = new Thickness(22) };
        var footer = new StackPanel { Spacing = StudioTheme.SpaceMd, Margin = new Thickness(0, 14, 0, 0), Children = {
            summary, new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                Spacing = StudioTheme.SpaceMd, Children = { cancel, apply } } } };
        DockPanel.SetDock(footer, Dock.Bottom); layout.Children.Add(footer);
        var intro = new TextBlock { Text = "Select teams and enter their chances. The game picks one opponent when it generates this map. Continue keeps that pick.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };
        DockPanel.SetDock(intro, Dock.Top); layout.Children.Add(intro);
        layout.Children.Add(new ScrollViewer { Content = rows });
        Content = layout; Update();
    }
}
