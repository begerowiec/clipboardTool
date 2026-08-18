namespace ClipboardTool;

internal sealed class MessageWindow : NativeWindow, IDisposable
{
    private readonly Action<int> _onHotkey;
    private readonly Action _onClipboardUpdate;

    public MessageWindow(Action<int> onHotkey, Action onClipboardUpdate)
    {
        _onHotkey = onHotkey;
        _onClipboardUpdate = onClipboardUpdate;
        CreateHandle(new CreateParams());
        NativeMethods.AddClipboardFormatListener(Handle);
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case NativeMethods.WM_HOTKEY:
                _onHotkey(m.WParam.ToInt32());
                break;
            case NativeMethods.WM_CLIPBOARDUPDATE:
                _onClipboardUpdate();
                break;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        NativeMethods.RemoveClipboardFormatListener(Handle);
        DestroyHandle();
    }
}
