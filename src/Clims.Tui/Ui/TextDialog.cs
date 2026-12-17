using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Clims.Tui.Ui;

/// <summary>A modal dialog with an input box, for the settings that are typed: names, addresses, paths, colours.</summary>
public static class TextDialog
{
    private const int MaxWidth = 90;

    /// <summary>Shows the dialog until the text is taken with OK or Enter, or given up with Cancel or Esc.</summary>
    /// <param name="app">The running application.</param>
    /// <param name="name">What is being typed (the dialog's title).</param>
    /// <param name="text">The text to start from; it is selected, so typing replaces it.</param>
    /// <param name="hint">A short explanation under the box, or nothing.</param>
    /// <param name="accept">Takes the text: null when it did, else why it did not. The dialog then stays open and shows that.</param>
    public static void Show(IApplication app, string name, string text, string hint, Func<string, string?> accept)
    {
        var width = Math.Clamp(app.Screen.Width - 8, 20, MaxWidth);
        using var dialog = DialogParts.Create(name);

        var box = new TextField { X = 0, Y = 0, Width = width, Height = 1, Text = text };
        var hintLabel = new Label { X = 0, Y = 2, Width = width, Height = Dim.Auto(DimAutoStyle.Text), Text = hint };
        hintLabel.SetScheme(new Scheme(Theme.Dim));
        var problem = new Label { X = 0, Y = Pos.Bottom(hintLabel), Width = width, Height = 1 };
        problem.SetScheme(new Scheme(new Attribute(Theme.Warn, Theme.Bg)));
        dialog.Add(box, hintLabel, problem);

        void Take()
        {
            if (accept(box.Text) is { } why)
            {
                problem.Text = why;
                box.SetFocus();
            }
            else
            {
                dialog.RequestStop();
            }
        }

        var cancel = DialogParts.Button("_Cancel");
        var ok = DialogParts.Button("_OK");
        ok.Accepting += (_, e) =>
        {
            e.Handled = true; // the dialog would close, also when the text is not accepted
            Take();
        };
        box.Accepting += (_, e) =>
        {
            e.Handled = true;
            Take();
        };
        dialog.AddButton(cancel);
        dialog.AddButton(ok);
        dialog.Initialized += (_, _) =>
        {
            box.SetFocus();
            box.SelectAll();
        };

        app.Run(dialog);
    }
}
