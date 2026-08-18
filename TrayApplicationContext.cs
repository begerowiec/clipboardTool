namespace ClipboardTool;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private const int HotkeyHistoryId = 1;
    private const int HotkeyPermanentId = 2;

    private const uint VkH = 0x48;
    private const uint VkP = 0x50;

    private readonly NotifyIcon _notifyIcon;
    private readonly MessageWindow _messageWindow;
    private readonly List<ClipboardEntry> _history;

    private int _suppressClipboardCapture;
    private HistoryForm? _historyForm;
    private string _permanentText;

    public TrayApplicationContext()
    {
        _history = Storage.LoadHistory();
        _permanentText = Storage.LoadPermanentText();

        _messageWindow = new MessageWindow(OnHotkey, OnClipboardUpdate);

        RegisterHotkeys();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Clipboard history (Ctrl+Alt+H)", null, (_, _) => ShowHistoryPopup());
        menu.Items.Add("Set permanent text (Ctrl+Alt+P pastes it)", null, (_, _) => EditPermanentText());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Clear history", null, (_, _) => ClearHistory());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _notifyIcon = new NotifyIcon
        {
            Icon = IconFactory.CreateClipboardIcon(),
            Visible = true,
            Text = "ClipboardTool (Ctrl+Alt+H history, Ctrl+Alt+P paste permanent text)",
            ContextMenuStrip = menu
        };

        _notifyIcon.DoubleClick += (_, _) => ShowHistoryPopup();
    }

    private void RegisterHotkeys()
    {
        var okH = NativeMethods.RegisterHotKey(_messageWindow.Handle, HotkeyHistoryId,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, VkH);
        var okP = NativeMethods.RegisterHotKey(_messageWindow.Handle, HotkeyPermanentId,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, VkP);

        if (!okH || !okP)
        {
            MessageBox.Show(
                "Failed to register one of the hotkeys (Ctrl+Alt+H / Ctrl+Alt+P).\n" +
                "It may already be in use by another program. Change the hotkey in the source code if needed.",
                "ClipboardTool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnHotkey(int id)
    {
        switch (id)
        {
            case HotkeyHistoryId:
                ShowHistoryPopup();
                break;
            case HotkeyPermanentId:
                _ = PastePermanentTextAsync();
                break;
        }
    }

    private void OnClipboardUpdate()
    {
        if (_suppressClipboardCapture > 0)
        {
            _suppressClipboardCapture--;
            return;
        }

        try
        {
            if (!Clipboard.ContainsText())
                return;

            var text = Clipboard.GetText();
            if (string.IsNullOrEmpty(text))
                return;

            if (_history.Count > 0 && _history[0].Text == text)
                return;

            _history.Insert(0, new ClipboardEntry { Text = text, Timestamp = DateTime.Now });
            if (_history.Count > Storage.MaxHistoryEntries)
                _history.RemoveRange(Storage.MaxHistoryEntries, _history.Count - Storage.MaxHistoryEntries);

            Storage.SaveHistory(_history);
        }
        catch
        {
            // Clipboard can be locked by another process momentarily; ignore.
        }
    }

    private void ShowHistoryPopup()
    {
        if (_historyForm is { IsDisposed: false })
        {
            _historyForm.Close();
        }

        _historyForm = new HistoryForm(_history, () => Storage.SaveHistory(_history));
        _historyForm.EntrySelected += entry =>
        {
            // Clipboard.SetText copies with OleFlushClipboard, which fires TWO
            // WM_CLIPBOARDUPDATE notifications per call, not one.
            _suppressClipboardCapture += 2;
            Clipboard.SetText(entry.Text);
        };
        _historyForm.FormClosed += (_, _) => _historyForm = null;
        _historyForm.ShowNearCursor();
    }

    private async Task PastePermanentTextAsync()
    {
        if (string.IsNullOrEmpty(_permanentText))
        {
            _notifyIcon.ShowBalloonTip(2000, "ClipboardTool",
                "No permanent text set yet. Right-click the tray icon to set one.",
                ToolTipIcon.Info);
            return;
        }

        IDataObject? previousData = null;
        try
        {
            // Clipboard.GetDataObject() can be delay-rendered (data fetched lazily on
            // first access), so we must eagerly copy every format out right now -
            // otherwise, once we overwrite the clipboard below, the "previous" data
            // object would resolve to the new content (or nothing) instead of the old one.
            var current = Clipboard.GetDataObject();
            if (current != null)
            {
                var eagerCopy = new DataObject();
                foreach (var format in current.GetFormats(false))
                {
                    try
                    {
                        var data = current.GetData(format, false);
                        if (data != null)
                            eagerCopy.SetData(format, data);
                    }
                    catch
                    {
                        // some formats can fail to materialize; skip them
                    }
                }
                previousData = eagerCopy;
            }
        }
        catch
        {
            // ignore, nothing to restore
        }

        // Clipboard.SetText / SetDataObject(..., copy: true) fire TWO WM_CLIPBOARDUPDATE
        // notifications per call (OleSetClipboard + OleFlushClipboard), not one.
        _suppressClipboardCapture += 2;
        Clipboard.SetText(_permanentText);

        // The physical Ctrl/Alt keys from the hotkey combo are very likely still held down
        // by the user at this point. Without releasing them, the synthetic "^v" below would
        // be interpreted by the foreground app as Ctrl+Alt+V (since the real Alt is still
        // down), which most apps don't bind to paste - so nothing visibly happens. Force-release
        // the modifiers first so only a clean Ctrl+V reaches the target window.
        NativeMethods.keybd_event(NativeMethods.VK_MENU, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
        NativeMethods.keybd_event(NativeMethods.VK_CONTROL, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
        NativeMethods.keybd_event(NativeMethods.VK_SHIFT, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
        await Task.Delay(30);

        SendKeys.SendWait("^v");

        await Task.Delay(200);

        try
        {
            _suppressClipboardCapture += 2;
            if (previousData != null)
                Clipboard.SetDataObject(previousData, true);
            else
                Clipboard.Clear();
        }
        catch
        {
            // ignore restore failures
        }
    }

    private void EditPermanentText()
    {
        using var form = new PermanentTextForm(_permanentText);
        if (form.ShowDialog() == DialogResult.OK)
        {
            _permanentText = form.ResultText;
            Storage.SavePermanentText(_permanentText);
        }
    }

    private void ClearHistory()
    {
        var result = MessageBox.Show("Clear the entire clipboard history?", "ClipboardTool",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (result == DialogResult.Yes)
        {
            _history.Clear();
            Storage.SaveHistory(_history);
        }
    }

    private void ExitApp()
    {
        NativeMethods.UnregisterHotKey(_messageWindow.Handle, HotkeyHistoryId);
        NativeMethods.UnregisterHotKey(_messageWindow.Handle, HotkeyPermanentId);
        _messageWindow.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        ExitThread();
    }
}
