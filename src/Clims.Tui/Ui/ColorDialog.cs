using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Views;

namespace Clims.Tui.Ui;

/// <summary>A modal dialog with Terminal.Gui's colour picker, for fine tuning one colour of the theme.</summary>
public static class ColorDialog
{
    /// <summary>Shows the dialog and returns the colour chosen with OK, or null when it was cancelled (Esc or Cancel).</summary>
    /// <param name="app">The running application.</param>
    /// <param name="name">What the colour is for (the dialog's title).</param>
    /// <param name="initial">The colour to start from.</param>
    public static Color? Show(IApplication app, string name, Color initial)
    {
        using var dialog = DialogParts.Create($"Colour: {name}");
        var picker = new ColorPicker { X = 0, Y = 0 };
        picker.Style.ColorModel = ColorModel.HSL;
        picker.Style.ShowTextFields = true;
        picker.Style.ShowColorName = false;
        picker.ApplyStyleChanges();
        picker.Value = initial;
        dialog.Add(picker);
        dialog.AddButton(DialogParts.Button("_Cancel"));
        dialog.AddButton(DialogParts.Button("_OK"));

        app.Run(dialog);

        // Button 1 is OK; Esc leaves no result.
        return dialog.Result == 1 ? picker.SelectedColor : null;
    }
}
