using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Win32.Input;
using Reticle.Core;
using Reticle.Settings.ViewModels;

namespace Reticle.Settings.Controls;

/// <summary>Tıklanınca basılan ilk tuş birleşimini kısayol yapan düğme. Esc vazgeçer.</summary>
public sealed class HotkeyBox : Button
{
    // Basılı tutulan tuş tekrarlayıp yakalamayı yeniden başlatmasın; bırakılana kadar yok sayılır.
    private Key _held;

    protected override Type StyleKeyOverride => typeof(Button);

    private SettingsViewModel? Settings => DataContext as SettingsViewModel;

    protected override void OnClick()
    {
        base.OnClick();
        Focus();
        Settings?.Listen();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_held != Key.None && e.Key == _held)
        {
            e.Handled = true;
            return;
        }
        if (Settings is not { IsListening: true } settings)
        {
            if (e.Key == Key.Enter)
                _held = e.Key;
            base.OnKeyDown(e);
            return;
        }
        if (e.Key == Key.Tab && e.KeyModifiers is (KeyModifiers.None or KeyModifiers.Shift))
            return; // Klavyeyle gezinen burada sıkışmasın.

        e.Handled = true;
        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
        {
            settings.StopListening();
            return;
        }
        var key = KeyInterop.VirtualKeyFromKey(e.Key);
        if (key == 0 || IsModifier(e.Key))
            return;
        _held = e.Key;
        settings.Capture(new Hotkey(ToWin32(e.KeyModifiers), (uint)key));
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (_held != Key.None && e.Key == _held)
        {
            _held = Key.None;
            e.Handled = true;
            return;
        }
        base.OnKeyUp(e);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _held = Key.None;
        Settings?.StopListening();
    }

    private static bool IsModifier(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    /// <summary>RegisterHotKey'in MOD_* değerleri.</summary>
    private static uint ToWin32(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Alt) ? 1u : 0)
        | (modifiers.HasFlag(KeyModifiers.Control) ? 2u : 0)
        | (modifiers.HasFlag(KeyModifiers.Shift) ? 4u : 0)
        | (modifiers.HasFlag(KeyModifiers.Meta) ? 8u : 0);
}
