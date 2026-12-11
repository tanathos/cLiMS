using Terminal.Gui.App;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;

namespace Clims.Tui.Ui;

/// <summary>
/// Makes the numeric keypad act like the main keys. A terminal speaking the kitty keyboard protocol reports each keypad key
/// with a code of its own (keypad Enter is 57414, not 13), which Terminal.Gui passes on as is, so no view knew it: they now
/// arrive as Enter, the digits, the operators and the arrows, with the modifiers that were held.
/// </summary>
public static class KeypadKeys
{
    private const int First = 57399; // KP_0

    // From KP_0 (57399) to KP_DELETE (57426), in the order of the protocol's table; KP_BEGIN (57427, the 5 without Num Lock) has no match.
    private static readonly KeyCode[] Main =
    [
        KeyCode.D0, KeyCode.D1, KeyCode.D2, KeyCode.D3, KeyCode.D4, KeyCode.D5, KeyCode.D6, KeyCode.D7, KeyCode.D8, KeyCode.D9,
        (KeyCode)'.', (KeyCode)'/', (KeyCode)'*', (KeyCode)'-', (KeyCode)'+', KeyCode.Enter, (KeyCode)'=', (KeyCode)',',
        KeyCode.CursorLeft, KeyCode.CursorRight, KeyCode.CursorUp, KeyCode.CursorDown,
        KeyCode.PageUp, KeyCode.PageDown, KeyCode.Home, KeyCode.End, KeyCode.Insert, KeyCode.Delete,
    ];

    private const KeyCode Modifiers = KeyCode.ShiftMask | KeyCode.CtrlMask | KeyCode.AltMask;

    /// <summary>The main key a keypad key stands for, with the same modifiers; null when <paramref name="key"/> is not a keypad key.</summary>
    public static Key? ToMain(Key key)
    {
        var code = key.KeyCode & ~Modifiers;
        var index = (int)code - First;
        if (index < 0 || index >= Main.Length)
        {
            return null;
        }

        return new Key(Main[index] | (key.KeyCode & Modifiers));
    }

    /// <summary>
    /// From now on, a keypad key reaching <paramref name="keyboard"/> is sent again as its main key, and itself goes no further.
    /// Call it before anything else listens, so every handler sees the main key only.
    /// </summary>
    public static void Translate(IKeyboard keyboard) =>
        keyboard.KeyDown += (_, key) =>
        {
            if (!key.Handled && ToMain(key) is { } main)
            {
                key.Handled = true;
                keyboard.RaiseKeyDownEvent(main);
            }
        };
}
