using Terminal.Gui.Drivers;
using Terminal.Gui.Input;

namespace Clims.Tui.Ui;

/// <param name="Bold">Optional part of <paramref name="Text"/> (start, length) drawn in bold.</param>
/// <param name="Cover">
/// A small cover on the left (null: none). A row with one is two lines tall: <paramref name="Caption"/> on the first line and
/// <paramref name="Text"/>, in bold (or only its <paramref name="Bold"/> part), on the second; without a caption the text takes the first line.
/// </param>
/// <param name="Caption">The line above the text of a row with a cover (an album's artist), or null.</param>
public sealed record Row(
    string Text,
    string Right = "",
    RowKind Kind = RowKind.Item,
    object? Data = null,
    (int Start, int Length)? Bold = null,
    CoverKey? Cover = null,
    string? Caption = null)
{
    /// <summary>Lines the row takes in a <see cref="RowList"/>.</summary>
    public int Height => Cover is null ? 1 : 2;
}
