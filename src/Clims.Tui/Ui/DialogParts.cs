using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Clims.Tui.Ui;

/// <summary>What the dialogs of the app have in common: the frame, the colours, Esc, and the buttons.</summary>
internal static class DialogParts
{
    public static Dialog Create(string title)
    {
        var dialog = new Dialog { Title = title, BorderStyle = LineStyle.Single, ShadowStyle = ShadowStyles.None };
        dialog.SetScheme(Theme.Dark);
        // The main window takes Esc away from Terminal.Gui (it would quit the app), so a dialog has to close on it by itself.
        dialog.KeyDown += (_, key) =>
        {
            if (key == Key.Esc)
            {
                key.Handled = true;
                dialog.RequestStop();
            }
        };
        return dialog;
    }

    /// <summary>A button like the app's own: a plain filled label, no brackets, no shadow.</summary>
    public static Button Button(string title)
    {
        var button = new Button { Title = title, NoDecorations = true, ShadowStyle = ShadowStyles.None };
        button.SetScheme(new Scheme(new Attribute(Theme.Fg, Theme.BgAlt))
        {
            Focus = Theme.Selected,
            HotNormal = new Attribute(Theme.Accent, Theme.BgAlt),
            HotFocus = new Attribute(Theme.Accent, Theme.BgSelected),
        });
        return button;
    }
}
