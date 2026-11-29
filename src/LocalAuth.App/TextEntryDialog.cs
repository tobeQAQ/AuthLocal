using LocalAuth.Core;

namespace LocalAuth.App;

internal sealed class TextEntryDialog : Form
{
    private readonly TextBox _body;
    private readonly SearchBox _find;
    private readonly Label _findStatus;
    private readonly CheckBox _protect;
    internal bool RequireUnlock => _protect.Checked;
    internal Account? Result { get; private set; }

    internal TextEntryDialog(Account? original, bool protect)
    {
        Theme.ConfigureDialog(this, original is null ? "新建纯文本" : "编辑纯文本", new Size(820, 590));
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimumSize = new Size(590, 385);
        Controls.Add(Theme.Label("名称", 24, 14, 760, 25));
        var title = Theme.TextBox(24, 42, 772);
        title.Text = original?.Issuer ?? "";
        title.MaxLength = 120;
        title.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(title);
        Controls.Add(Theme.Label("正文", 24, 80, 74, 24));
        _findStatus = Theme.Label("", 103, 80, 121, 24, 8.5f, Theme.Muted);
        _find = new SearchBox
        {
            Location = new Point(464, 78), Width = 202,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            PlaceholderText = "查找正文 · Ctrl+F", AccessibleName = "查找正文 · Ctrl+F"
        };
        var next = Theme.Button("下一个 · F3", 678, 76, 118);
        next.Height = 29;
        next.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        next.Click += (_, _) => FindNext();
        _find.TextChanged += (_, _) => _findStatus.Text = "";
        _body = Theme.TextBox(24, 108, 772);
        _body.MaxLength = Account.MaxTextLength;
        _body.Multiline = true;
        _body.ScrollBars = ScrollBars.Vertical;
        _body.AcceptsReturn = true;
        _body.AcceptsTab = true;
        _body.Size = new Size(772, 365);
        _body.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _body.AccessibleName = "正文";
        _body.HideSelection = false;
        _body.Text = original?.Secret ?? "";
        Controls.AddRange([_body, _findStatus, _find, next]);

        _protect = new CheckBox
        {
            Text = "设为私密", Checked = protect,
            Location = new Point(24, 482), Size = new Size(256, 25),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Font = Theme.Font(9)
        };
        var count = Theme.Label("", 552, 482, 244, 25, 9, Theme.Muted);
        count.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        count.TextAlign = ContentAlignment.MiddleRight;
        void UpdateCount() => count.Text = UiText.F("{0} / {1} 字符", _body.TextLength, Account.MaxTextLength);
        _body.TextChanged += (_, _) => { UpdateCount(); _findStatus.Text = ""; };
        UpdateCount();
        var error = Theme.Label("", 24, 519, 510, 44, 9, Color.Firebrick);
        error.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        var cancel = Theme.Button("取消", 563, 519, 108);
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        var save = Theme.Button("保存", 684, 519, 112, true);
        save.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        save.Click += (_, _) =>
        {
            try
            {
                Result = ((original ?? new Account()) with { Kind = "Text", Issuer = title.Text, Secret = _body.Text }).Normalize();
                DialogResult = DialogResult.OK;
            }
            catch (FormatException ex) { error.Text = UiText.T(ex.Message); }
        };
        Controls.AddRange([_protect, count, error, cancel, save]);
        AcceptButton = save;
        CancelButton = cancel;
        Shown += (_, _) =>
        {
            if (original is null) title.Focus();
            else
            {
                _body.Select(0, 0);
                _body.Focus();
                _body.ScrollToCaret();
            }
        };
    }

    private void FindNext()
    {
        var query = _find.Text;
        if (query.Length == 0) { _find.Focus(); return; }
        var start = _body.SelectionStart + _body.SelectionLength;
        var text = _body.Text;
        var match = text.IndexOf(query, start, StringComparison.OrdinalIgnoreCase);
        if (match < 0 && start > 0) match = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        _findStatus.Text = match < 0 ? UiText.T("未找到匹配") : "";
        if (match < 0) return;
        _body.Select(match, query.Length);
        _body.Focus();
        _body.ScrollToCaret();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.S:
                AcceptButton?.PerformClick();
                return true;
            case Keys.Control | Keys.F:
                _find.Focus();
                _find.SelectAll();
                return true;
            case Keys.F3 when !_find.IsComposing:
                FindNext();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData != Keys.Enter || !_find.Focused) return base.ProcessDialogKey(keyData);
        if (_find.IsComposing) return false;
        FindNext();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _body.Clear(); _find.Clear(); }
        base.Dispose(disposing);
    }
}
