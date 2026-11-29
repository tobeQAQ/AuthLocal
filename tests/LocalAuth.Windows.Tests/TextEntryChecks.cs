using LocalAuth.Core;

internal static partial class Program
{
    private static async Task RunTextEntryChecks()
    {
        var folder = Path.Combine(Temporary, "text-entry");
        var form = CreateForm(folder);
        form.Show();
        var body = "  " + string.Concat(Enumerable.Repeat("示例・Résumé 🌙\r\n\tIndented line  \r\n\r\n", 3900)) + " last  ";
        var resized = false;
        using (var edit = WhenDialog("TextEntryDialog", dialog =>
        {
            var inputs = dialog.Controls.OfType<TextBox>().ToArray();
            var field = inputs.Single(t => t.Multiline);
            inputs.Single(t => !t.Multiline && t.PlaceholderText.Length == 0).Text = "Long text fixture";
            field.Text = body;
            var before = field.Size;
            dialog.ClientSize += new Size(110, 85);
            dialog.PerformLayout();
            resized = field.AcceptsReturn && field.AcceptsTab && field.Width > before.Width && field.Height > before.Height;
            dialog.AcceptButton!.PerformClick();
        })) await (Task)Call(form, "EditAccountAsync", null!, "Text")!;
        Check(resized, "multiline text editor expands in both directions");
        var card = Cards(form).Single();
        var note = CardAccount(card);
        Check(note.Kind == "Text" && note.Secret == body && body.Length > 100_000, "real add dialog saves long text verbatim");
        Call(card, "OnMouseClick", new MouseEventArgs(MouseButtons.Left, 1, 45, 97, 0));
        Check(ReadClipboard() == body, "one click copies the full multiline note");
        using var receiver = new Form { Text = "TXT paste target", Width = 480, Height = 190 };
        using var target = new TextBox { Multiline = true, Dock = DockStyle.Fill, MaxLength = Account.MaxTextLength };
        receiver.Controls.Add(target);
        receiver.Show();
        receiver.Activate();
        PasteAndCheck(target, body, "long note pastes into another window with whitespace intact");
        Exit(form);
        form = CreateForm(folder);
        form.Show();
        Check(CardAccount(Cards(form).Single()).Secret == body, "long saved text survives restart");

        const string clipboardMarker = "preexisting clipboard value";
        Clipboard.SetDataObject(clipboardMarker, true);
        card = Cards(form).Single();
        var openBounds = Property<Rectangle>(card, "OpenTextBounds");
        var openClick = new MouseEventArgs(MouseButtons.Left, 1, openBounds.Left + 2, openBounds.Top + 2, 0);
        var opened = false;
        using (var read = WhenDialog("TextEntryDialog", dialog =>
        {
            opened = true;
            var field = Get<TextBox>(dialog, "_body");
            var find = Get<TextBox>(dialog, "_find");
            var msg = Message.Create(dialog.Handle, 0x0100, IntPtr.Zero, IntPtr.Zero);
            Check(field.Text == body && field.SelectionStart == 0 && field.SelectionLength == 0, "opening a long note shows the beginning with no accidental selection");
            Call(dialog, "ProcessCmdKey", msg, Keys.Control | Keys.F);
            Check(find.Focused, "Ctrl+F focuses the note search field");
            find.Text = "indented line";
            Call(dialog, "ProcessDialogKey", Keys.Enter);
            var firstMatch = field.SelectionStart;
            Check(field.SelectedText == "Indented line" && firstMatch == body.IndexOf("Indented line", StringComparison.Ordinal), "Enter finds the first case-insensitive match in the note");
            Call(dialog, "ProcessCmdKey", msg, Keys.F3);
            Check(field.SelectedText == "Indented line" && field.SelectionStart > firstMatch, "F3 selects the next occurrence");
            field.Select(body.Length, 0);
            Call(dialog, "ProcessCmdKey", msg, Keys.F3);
            Check(field.SelectionStart == firstMatch, "find wraps from the end back to the first match");
            find.Text = "absent test phrase";
            Call(dialog, "ProcessCmdKey", msg, Keys.F3);
            Check(Get<Label>(dialog, "_findStatus").Text.Length > 0 && field.Text == body, "an unsuccessful search shows feedback and preserves the text");
            dialog.CancelButton!.PerformClick();
        })) Call(card, "OnMouseClick", openClick);
        Check(opened && ReadClipboard() == clipboardMarker, "the card's Open action edits without replacing the clipboard");

        var updated = body + "\r\n\tEdited  ";
        using (var edit = WhenDialog("TextEntryDialog", dialog =>
        {
            dialog.Controls.OfType<TextBox>().Single(t => t.Multiline).AppendText("\r\n\tEdited  ");
            dialog.Controls.OfType<CheckBox>().Single().Checked = true;
            var msg = Message.Create(dialog.Handle, 0x0100, (IntPtr)Keys.S, IntPtr.Zero);
            Call(dialog, "ProcessCmdKey", msg, Keys.Control | Keys.S);
        }))
        using (var fill = FillPasswordDialog("13579"))
            await (Task)Call(form, "EditAccountAsync", note, "TOTP")!;
        Check(CardAccount(Cards(form).Single()).Id == note.Id && CardAccount(Cards(form).Single()).Secret == updated,
            "editing text with Ctrl+S can move it to private storage while keeping the same ID");
        Call(form, "LockVault", "test");
        card = Cards(form).Single();
        Check(Locked(card) && CardAccount(card).Kind == "Text" && CardAccount(card).Secret.Length == 0,
            "locked text index contains the title and type without any body");
        var filter = Get<Button>(form, "_typeButton").ContextMenuStrip!;
        filter.Items[1].PerformClick();
        Check(!Cards(form).Any(), "code filter excludes plain text");
        filter.Items[3].PerformClick();
        Check(Cards(form).Count() == 1 && Locked(Cards(form).Single()), "text filter includes locked text entries");
        var prompted = false;
        var exposed = false;
        using (var cancel = CancelPasswordDialog("PasswordDialog", () => prompted = true))
        using (var guard = CancelPasswordDialog("TextEntryDialog", () => exposed = true))
            Call(Cards(form).Single(), "OnKeyDown", new KeyEventArgs(Keys.F2));
        Check(prompted && !exposed && ReadClipboard() == clipboardMarker && Locked(Cards(form).Single()),
            "F2 on a private note prompts for unlock and cancel leaves it locked");
        var unlockedEditor = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (var fill = FillPasswordDialog("13579"))
        using (var read = WhenDialog("TextEntryDialog", dialog =>
        {
            var text = Get<TextBox>(dialog, "_body").Text;
            dialog.CancelButton!.PerformClick();
            unlockedEditor.SetResult(text);
        }))
        {
            Call(Cards(form).Single(), "OnKeyDown", new KeyEventArgs(Keys.F2));
            Check(await unlockedEditor.Task.WaitAsync(TimeSpan.FromSeconds(10)) == updated && ReadClipboard() == clipboardMarker,
                "F2 opens the saved private note only after authentication without copying it");
        }
        Call(form, "LockVault", "test");
        using (var cancel = CancelPasswordDialog())
            await (Task)Call(form, "CopyFromCardAsync", CardAccount(Cards(form).Single()))!;
        Check(ReadClipboard() == clipboardMarker, "cancelling private text unlock keeps the clipboard intact");
        using (var fill = FillPasswordDialog("13579"))
            await (Task)Call(form, "CopyFromCardAsync", CardAccount(Cards(form).Single()))!;
        Check(ReadClipboard() == updated, "unlocking a private note copies its edited contents in full");
        Exit(form);
    }
}
