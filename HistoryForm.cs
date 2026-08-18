namespace ClipboardTool;

internal sealed class HistoryForm : Form
{
    private const int DeleteZoneWidth = 30;

    private readonly List<ClipboardEntry> _history;
    private readonly Action _onHistoryChanged;
    private readonly ListBox _listBox;
    private readonly Button _clearAllButton;
    private bool _suppressDeactivateClose;

    public event Action<ClipboardEntry>? EntrySelected;

    public HistoryForm(List<ClipboardEntry> history, Action onHistoryChanged)
    {
        _history = history;
        _onHistoryChanged = onHistoryChanged;

        Text = "Clipboard history";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(420, 360);
        KeyPreview = true;

        _clearAllButton = new Button
        {
            Text = "Clear All History",
            Dock = DockStyle.Top,
            Height = 38,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.FromArgb(180, 40, 40),
            BackColor = Color.FromArgb(255, 235, 235)
        };
        _clearAllButton.FlatAppearance.BorderColor = Color.FromArgb(220, 150, 150);
        _clearAllButton.Click += (_, _) => ClearAll();

        _listBox = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f),
            IntegralHeight = false,
            HorizontalScrollbar = true,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 24
        };

        _listBox.DrawItem += ListBox_DrawItem;
        _listBox.MouseUp += ListBox_MouseUp;
        _listBox.MouseMove += ListBox_MouseMove;

        _listBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && _listBox.SelectedItem is Item item)
            {
                TrySelect(item);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete && _listBox.SelectedItem is Item selected)
            {
                DeleteEntry(selected.Entry);
                e.Handled = true;
            }
        };

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                Close();
        };

        // Showing a modal dialog owned by this form (e.g. the "clear all" confirmation)
        // also fires Deactivate on the owner - without this guard, the popup would
        // close itself out from under the confirmation dialog before the user can answer.
        Deactivate += (_, _) =>
        {
            if (!_suppressDeactivateClose)
                Close();
        };

        Controls.Add(_listBox);
        Controls.Add(_clearAllButton);

        RefreshItems();
    }

    private void ListBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
            return;

        e.DrawBackground();

        var bounds = e.Bounds;
        var item = _listBox.Items[e.Index];

        if (item is Item historyItem)
        {
            var textRect = new Rectangle(bounds.X + 4, bounds.Y, bounds.Width - DeleteZoneWidth - 8, bounds.Height);
            TextRenderer.DrawText(e.Graphics, historyItem.ToString(), _listBox.Font, textRect, e.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            var iconRect = new Rectangle(bounds.Right - DeleteZoneWidth, bounds.Y, DeleteZoneWidth, bounds.Height);
            DrawTrashIcon(e.Graphics, iconRect);
        }
        else
        {
            var textRect = new Rectangle(bounds.X + 4, bounds.Y, bounds.Width - 8, bounds.Height);
            TextRenderer.DrawText(e.Graphics, item?.ToString() ?? string.Empty, _listBox.Font, textRect, e.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        e.DrawFocusRectangle();
    }

    private static void DrawTrashIcon(Graphics g, Rectangle cell)
    {
        var size = 14;
        var x = cell.X + (cell.Width - size) / 2;
        var y = cell.Y + (cell.Height - size) / 2;

        using var pen = new Pen(Color.FromArgb(190, 90, 90), 1.3f);

        // lid
        g.DrawLine(pen, x + 1, y + 3, x + size - 1, y + 3);
        g.DrawLine(pen, x + 4, y + 3, x + 4, y + 1);
        g.DrawLine(pen, x + size - 4, y + 3, x + size - 4, y + 1);
        g.DrawLine(pen, x + 4, y + 1, x + size - 4, y + 1);

        // body
        var body = new Rectangle(x + 2, y + 5, size - 4, size - 6);
        g.DrawRectangle(pen, body);
        g.DrawLine(pen, body.X + body.Width / 3, body.Y + 1, body.X + body.Width / 3, body.Bottom - 1);
        g.DrawLine(pen, body.Right - body.Width / 3, body.Y + 1, body.Right - body.Width / 3, body.Bottom - 1);
    }

    private void ListBox_MouseMove(object? sender, MouseEventArgs e)
    {
        var index = _listBox.IndexFromPoint(e.Location);
        Cursor = IsOverDeleteZone(index, e.Location) ? Cursors.Hand : Cursors.Default;
    }

    private void ListBox_MouseUp(object? sender, MouseEventArgs e)
    {
        var index = _listBox.IndexFromPoint(e.Location);
        if (index < 0 || index >= _listBox.Items.Count)
            return;

        if (_listBox.Items[index] is not Item item)
            return;

        if (IsOverDeleteZone(index, e.Location))
            DeleteEntry(item.Entry);
        else
            TrySelect(item);
    }

    private bool IsOverDeleteZone(int index, Point location)
    {
        if (index < 0 || index >= _listBox.Items.Count || _listBox.Items[index] is not Item)
            return false;

        var itemRect = _listBox.GetItemRectangle(index);
        var iconRect = new Rectangle(itemRect.Right - DeleteZoneWidth, itemRect.Top, DeleteZoneWidth, itemRect.Height);
        return iconRect.Contains(location);
    }

    private void TrySelect(Item item)
    {
        EntrySelected?.Invoke(item.Entry);
        Close();
    }

    private void DeleteEntry(ClipboardEntry entry)
    {
        _history.Remove(entry);
        _onHistoryChanged();
        RefreshItems();
    }

    private void ClearAll()
    {
        if (_history.Count == 0)
            return;

        _suppressDeactivateClose = true;
        var result = MessageBox.Show(this, "Clear the entire clipboard history?", "ClipboardTool",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        _suppressDeactivateClose = false;

        if (result == DialogResult.Yes)
        {
            _history.Clear();
            _onHistoryChanged();
            RefreshItems();
        }
    }

    private void RefreshItems()
    {
        var previousIndex = _listBox.SelectedIndex;

        _listBox.BeginUpdate();
        _listBox.Items.Clear();
        foreach (var entry in _history)
            _listBox.Items.Add(new Item(entry));

        if (_listBox.Items.Count == 0)
            _listBox.Items.Add("(history is empty)");
        _listBox.EndUpdate();

        if (_listBox.Items.Count > 0)
            _listBox.SelectedIndex = Math.Max(0, Math.Min(previousIndex, _listBox.Items.Count - 1));
    }

    public void ShowNearCursor()
    {
        var cursor = Cursor.Position;
        var screen = Screen.FromPoint(cursor).WorkingArea;

        var x = Math.Min(cursor.X, screen.Right - Width);
        var y = Math.Min(cursor.Y, screen.Bottom - Height);
        x = Math.Max(x, screen.Left);
        y = Math.Max(y, screen.Top);

        Location = new Point(x, y);
        Show();
        Activate();
        _listBox.Focus();
        if (_listBox.Items.Count > 0)
            _listBox.SelectedIndex = 0;
    }

    private sealed class Item
    {
        public ClipboardEntry Entry { get; }

        public Item(ClipboardEntry entry) => Entry = entry;

        public override string ToString()
        {
            var preview = Entry.Text.Replace("\r\n", " ").Replace("\n", " ").Trim();
            if (preview.Length > 70)
                preview = preview[..70] + "…";

            return $"[{Entry.Timestamp:HH:mm:ss dd.MM}]  {preview}";
        }
    }
}
