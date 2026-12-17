using Clims.Tui.Ui;
using Terminal.Gui.Drivers;
using Terminal.Gui.Input;

namespace Clims.Tui.Tests;

public class KeypadKeysTests
{
    // What Terminal.Gui makes of the sequence a terminal speaking the kitty keyboard protocol sends for the key.
    private static Key Parsed(string sequence) => new KittyKeyboardPattern().GetKey("\x1b[" + sequence)!;

    [Fact]
    public void Keypad_enter_becomes_enter_and_keeps_its_modifiers()
    {
        Assert.Equal(Key.Enter, KeypadKeys.ToMain(Parsed("57414u")));
        Assert.Equal(Key.Enter.WithCtrl, KeypadKeys.ToMain(Parsed("57414;5u")));
    }

    [Fact]
    public void Keypad_digits_and_operators_become_the_main_keys()
    {
        Assert.Equal(Key.D0, KeypadKeys.ToMain(Parsed("57399u")));
        Assert.Equal(Key.D9, KeypadKeys.ToMain(Parsed("57408u")));
        Assert.Equal(new Key('+'), KeypadKeys.ToMain(Parsed("57413u")));
        Assert.Equal(new Key('-'), KeypadKeys.ToMain(Parsed("57412u")));
        Assert.Equal(new Key('.'), KeypadKeys.ToMain(Parsed("57409u")));
    }

    [Fact]
    public void Keypad_arrows_already_arrive_as_arrows_and_are_kept()
    {
        Assert.Equal(Key.CursorUp, Parsed("57419u"));
        Assert.Null(KeypadKeys.ToMain(Parsed("57419u")));
        Assert.Equal(Key.CursorUp, KeypadKeys.ToMain(new Key((KeyCode)57419))); // should a version pass them on raw
    }

    [Fact]
    public void Other_keys_are_left_alone()
    {
        Assert.Null(KeypadKeys.ToMain(Key.Enter));
        Assert.Null(KeypadKeys.ToMain(Key.A));
        Assert.Null(KeypadKeys.ToMain(Parsed("57427u"))); // the keypad 5 without Num Lock
    }
}
