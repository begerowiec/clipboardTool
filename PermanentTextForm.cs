namespace ClipboardTool;

internal sealed class PermanentTextForm : Form
{
    private readonly TextBox _textBox;

    public string ResultText { get; private set; } = string.Empty;

    public PermanentTextForm(string currentText)
    {
        Text = "Permanent clipboard text";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 220);

        var label = new Label
        {
            Text = "Text that will always be pasted when the hotkey is pressed:",
            Dock = DockStyle.Top,
            Height = 24,
            Padding = new Padding(8, 8, 8, 0)
        };

        _textBox = new TextBox
        {
            Multiline = true,
            Dock = DockStyle.Fill,
            Text = currentText,
            Font = new Font("Segoe UI", 10f),
            ScrollBars = ScrollBars.Vertical
        };

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8)
        };

        var okButton = new Button { Text = "Save", DialogResult = DialogResult.OK, Width = 90 };
        var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 };

        okButton.Click += (_, _) =>
        {
            ResultText = _textBox.Text;
        };

        buttonPanel.Controls.Add(okButton);
        buttonPanel.Controls.Add(cancelButton);

        Controls.Add(_textBox);
        Controls.Add(buttonPanel);
        Controls.Add(label);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }
}
