using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using McpServers.Desktop.Core.Models;

namespace McpServers.Desktop.Core.Services;

internal static class GridReader
{
    public static GridData Read(AutomationElement grid, int maxRows)
    {
        var headers = ReadHeaders(grid);
        return grid.Patterns.Grid.PatternOrDefault is { } pattern
            ? ReadWithGridPattern(pattern.RowCount.Value, pattern.ColumnCount.Value, pattern.GetItem, headers, maxRows)
            : ReadFromChildren(grid, headers, maxRows);
    }

    private static GridData ReadWithGridPattern(
        int rowCount,
        int columnCount,
        Func<int, int, AutomationElement> getCell,
        List<string> headers,
        int maxRows)
    {
        var rows = new List<IReadOnlyList<string>>();
        for (var row = 0; row < Math.Min(rowCount, maxRows); row++)
        {
            var cells = new string[columnCount];
            for (var column = 0; column < columnCount; column++)
            {
                cells[column] = CellText(getCell(row, column));
            }

            rows.Add(cells);
        }

        return new GridData(headers, rows, rows.Count, rowCount);
    }

    private static GridData ReadFromChildren(AutomationElement grid, List<string> headers, int maxRows)
    {
        var rowElements = grid.FindAllChildren()
            .Where(child => ElementReader.TypeOf(child) is ControlType.DataItem or ControlType.ListItem or ControlType.Custom)
            .Where(child => child.FindFirstChild(cf => cf.ByControlType(ControlType.HeaderItem)) is null)
            .ToList();

        var rows = rowElements
            .Take(maxRows)
            .Select(row => (IReadOnlyList<string>)row.FindAllChildren()
                .Where(cell => ElementReader.TypeOf(cell) is not (ControlType.Header or ControlType.HeaderItem))
                .Select(CellText)
                .ToList())
            .ToList();

        return new GridData(headers, rows, rows.Count, rowElements.Count);
    }

    private static List<string> ReadHeaders(AutomationElement grid)
    {
        if (grid.Patterns.Table.PatternOrDefault?.ColumnHeaders.ValueOrDefault is { Length: > 0 } columnHeaders)
        {
            return columnHeaders.Select(ElementReader.NameOf).ToList();
        }

        var header = grid.FindFirstChild(cf => cf.ByControlType(ControlType.Header));
        return header?.FindAllChildren(cf => cf.ByControlType(ControlType.HeaderItem)).Select(ElementReader.NameOf).ToList() ?? [];
    }

    private static string CellText(AutomationElement? cell)
    {
        if (cell is null)
        {
            return string.Empty;
        }

        if (ElementReader.ValueOf(cell) is { } value)
        {
            return value;
        }

        var content = cell.FindFirstChild();
        var text = content is null ? null : ElementReader.ValueOf(content) ?? ElementReader.NameOf(content);
        return ElementReader.Truncate(string.IsNullOrEmpty(text) ? ElementReader.NameOf(cell) : text)!;
    }
}
