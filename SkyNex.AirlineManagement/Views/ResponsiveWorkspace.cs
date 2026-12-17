using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace SkyNex.AirlineManagement.Views;

public static class ResponsiveWorkspace
{
    private sealed record Panels(FrameworkElement List, FrameworkElement Editor);

    private static readonly ConditionalWeakTable<Grid, Panels> CachedPanels = new();

    private static readonly DependencyProperty IsStackedProperty =
        DependencyProperty.RegisterAttached(
            "IsStacked",
            typeof(bool),
            typeof(ResponsiveWorkspace),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(ResponsiveWorkspace),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not Grid grid || e.NewValue is not true)
            return;

        grid.Loaded += (_, _) =>
        {
            var children = grid.Children
                .OfType<FrameworkElement>()
                .OrderBy(Grid.GetColumn)
                .ToArray();

            if (children.Length < 2)
                return;

            if (!CachedPanels.TryGetValue(grid, out _))
                CachedPanels.Add(grid, new Panels(children[0], children[1]));

            grid.SizeChanged += (_, _) => UpdateLayout(grid);
            UpdateLayout(grid);
        };
    }

    private static void UpdateLayout(Grid grid)
    {
        if (grid.ActualWidth <= 0 || !CachedPanels.TryGetValue(grid, out var panels))
            return;

        bool stackPanels = grid.ActualWidth < 980;
        if (grid.GetValue(IsStackedProperty) is bool current && current == stackPanels)
            return;

        grid.SetValue(IsStackedProperty, stackPanels);
        grid.RowDefinitions.Clear();

        if (stackPanels)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = new GridLength(0);

            Grid.SetRow(panels.List, 0);
            Grid.SetColumn(panels.List, 0);
            Grid.SetColumnSpan(panels.List, 2);
            Grid.SetRow(panels.Editor, 1);
            Grid.SetColumn(panels.Editor, 0);
            Grid.SetColumnSpan(panels.Editor, 2);
            panels.List.Margin = new Thickness(0);
            panels.Editor.Margin = new Thickness(0, 14, 0, 0);
        }
        else
        {
            grid.ColumnDefinitions[0].Width = new GridLength(1.7, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);

            Grid.SetRow(panels.List, 0);
            Grid.SetColumn(panels.List, 0);
            Grid.SetColumnSpan(panels.List, 1);
            Grid.SetRow(panels.Editor, 0);
            Grid.SetColumn(panels.Editor, 1);
            Grid.SetColumnSpan(panels.Editor, 1);
            panels.List.Margin = new Thickness(0, 0, 10, 0);
            panels.Editor.Margin = new Thickness(10, 0, 0, 0);
        }
    }
}

/// <summary>Adjusts KPI cards to fit the available content width.</summary>
public static class ResponsiveStatGrid
{
    private static readonly DependencyProperty BaseColumnsProperty =
        DependencyProperty.RegisterAttached(
            "BaseColumns",
            typeof(int),
            typeof(ResponsiveStatGrid),
            new PropertyMetadata(1));

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(ResponsiveStatGrid),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) =>
        (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) =>
        element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not UniformGrid grid || e.NewValue is not true)
            return;

        grid.Loaded += (_, _) =>
        {
            grid.SetValue(BaseColumnsProperty, Math.Max(1, grid.Columns));
            grid.SizeChanged += (_, _) => UpdateColumns(grid);
            UpdateColumns(grid);
        };
    }

    private static void UpdateColumns(UniformGrid grid)
    {
        if (grid.ActualWidth <= 0)
            return;

        int baseColumns = (int)grid.GetValue(BaseColumnsProperty);
        int columns = baseColumns switch
        {
            >= 4 when grid.ActualWidth < 620 => 1,
            >= 4 when grid.ActualWidth < 1180 => 2,
            3 when grid.ActualWidth < 520 => 1,
            3 when grid.ActualWidth < 860 => 2,
            _ => baseColumns
        };

        if (grid.Columns != columns)
            grid.Columns = columns;
    }
}
