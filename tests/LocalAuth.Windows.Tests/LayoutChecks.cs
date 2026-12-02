using System.Text;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using LocalAuth.Core;

internal static partial class Program
{
    private static async Task RunLayoutChecks()
    {
        var folder = Path.Combine(Temporary, "entry-layout");
        var form = CreateForm(folder);
        form.Show();
        var a = new Account { Kind = "Password", Issuer = "Alpha", Secret = "  sample@alpha  " };
        var b = new Account { Kind = "Password", Issuer = "Beta", Secret = "example-only-beta", Favorite = true };
        var secret = new Account { Kind = "Password", Issuer = "Locked example", Secret = "example-only-private" };
        Check((bool)Call(form, "Commit", new List<Account> { a, b }, false)!, "layout test saves ordinary fixtures");
        using (var fill = FillPasswordDialog("13579")) await (Task<bool>)Call(form, "UnlockPrivateAsync")!;
        Check((bool)Call(form, "Commit", new List<Account> { secret }, true)!, "layout test saves a private fixture");
        Call(form, "LockVault", "test");
        var privateFile = Path.Combine(folder, "accounts.vault");
        var ordinaryFile = Path.Combine(folder, "ordinary.local");
        var vaultBytes = File.ReadAllBytes(privateFile);
        var ordinaryBytes = File.ReadAllBytes(ordinaryFile);

        Call(form, "CopyCode", a);
        var gripCard = Cards(form).First(c => CardAccount(c).Id == b.Id);
        var dpiScale = gripCard.DeviceDpi / 96f;
        Call(gripCard, "OnMouseClick", new MouseEventArgs(MouseButtons.Left, 1, gripCard.Width - (int)(100 * dpiScale), (int)(25 * dpiScale), 0));
        Check(ReadClipboard() == a.Secret, "clicking the drag grip does not copy an entry");

        var locked = Cards(form).Single(Locked);
        Call(form, "ShowAccountMenu", CardAccount(locked), form.PointToScreen(new Point(150, 70)));
        var menu = Get<ContextMenuStrip>(form, "_accountMenu");
        var editItem = (ToolStripMenuItem)menu.Items[^1];
        using (var edit = WhenDialog("AppearanceDialog", dialog =>
        {
            dialog.Controls.OfType<TextBox>().Single().Text = "Work";
            dialog.Controls.OfType<ComboBox>().Single().SelectedIndex = 2;
            dialog.AcceptButton!.PerformClick();
        }))
        {
            menu.Close(ToolStripDropDownCloseReason.ItemClicked);
            editItem.PerformClick();
            var deadline = Environment.TickCount64 + 5000;
            while (!File.Exists(Path.Combine(folder, "entry-layout.local")) && Environment.TickCount64 < deadline)
                await Task.Delay(50);
        }
        var list = Get<FlowLayoutPanel>(form, "_cards");
        Check(list.Controls.OfType<Button>().Any(button => button.Name == "Work" && button.Text.Contains("Work")) && Locked(Cards(form).First()),
            "locked entry can receive a group from its actual card menu without unlocking");
        var grouped = Cards(form).First();
        Check(Property<int>(Get<object>(grouped, "_appearance"), "ColorIndex") == 2, "assigned color reaches the locked card");
        Check((bool)Call(form, "ReorderEntries", b.Id, secret.Id, false)!, "card drop can move an entry into another group");
        Check(Cards(form).Select(c => CardAccount(c).Id).SequenceEqual(new[] { b.Id, secret.Id, a.Id }), "group members are rendered in the chosen order");
        Check((bool)Call(form, "ReorderEntries", secret.Id, b.Id, false)!, "card drop can reorder entries within a group");
        Check(ReadClipboard() == a.Secret && vaultBytes.SequenceEqual(File.ReadAllBytes(privateFile)) && ordinaryBytes.SequenceEqual(File.ReadAllBytes(ordinaryFile)),
            "layout changes preserve clipboard and encrypted credential files");
        var layoutPath = Path.Combine(folder, "entry-layout.local");
        var storeBytes = File.ReadAllBytes(layoutPath);
        Check(!Encoding.UTF8.GetString(storeBytes).Contains("Work"), "local layout is protected at rest");
        Exit(form);

        // Simulate the 1.9.1 layout format, which has no collapse-state property.
        var entropy = Encoding.UTF8.GetBytes("LocalAuth|entry-layout|v1");
        var previous = JsonNode.Parse(ProtectedData.Unprotect(storeBytes, entropy, DataProtectionScope.CurrentUser))!.AsObject();
        previous.Remove("CollapsedGroups");
        File.WriteAllBytes(layoutPath, ProtectedData.Protect(Encoding.UTF8.GetBytes(previous.ToJsonString()), entropy, DataProtectionScope.CurrentUser));
        var restarted = CreateForm(folder);
        restarted.Show();
        var cards = Cards(restarted).ToArray();
        Check(cards.Select(c => CardAccount(c).Id).SequenceEqual(new[] { secret.Id, b.Id, a.Id }), "group layout and manual order persist after restart");
        Check(Locked(cards[0]) && CardAccount(cards[0]).Secret.Length == 0 && Property<int>(Get<object>(cards[0], "_appearance"), "ColorIndex") == 2,
            "layout reload preserves the color and private lock");
        Call(restarted, "CopyCode", b);
        Check(ReadClipboard() == b.Secret, "reordered entry still copies the correct password");

        list = Get<FlowLayoutPanel>(restarted, "_cards");
        Button WorkHeading() => list.Controls.OfType<Button>().Single(button => button.Name == "Work");
        var heading = WorkHeading();
        Check(heading.Text.StartsWith("-") && heading.Text.Contains("2"), "legacy layout opens with expanded group and item count");
        heading.Focus();
        heading.PerformClick();
        Check(WorkHeading().Text.StartsWith("+") && WorkHeading().Text.Contains("2") && Cards(restarted).Select(CardAccount).Single().Id == a.Id,
            "clicking group heading collapses both ordinary and locked members while keeping its count");
        Check(ReadClipboard() == b.Secret && Get<OpenVault?>(restarted, "_vault") is null && WorkHeading().Focused,
            "collapsing a group preserves clipboard, private lock and heading focus");
        var search = Get<TextBox>(restarted, "_search");
        search.Text = "ｗＯＲＫ";
        Check(Cards(restarted).Select(CardAccount).Select(account => account.Id).SequenceEqual(new[] { secret.Id, b.Id }),
            "group name search includes members hidden by collapse state");
        search.Text = "work locked";
        Check(CardAccount(Cards(restarted).Single()).Id == secret.Id && Locked(Cards(restarted).Single()),
            "search combines group and entry names while keeping private contents locked");
        search.Clear();
        Check(WorkHeading().Text.StartsWith("+") && Cards(restarted).Count() == 1,
            "clearing search restores the saved collapsed group");
        var filter = Get<Button>(restarted, "_typeButton").ContextMenuStrip!;
        filter.Items[2].PerformClick();
        Check(Cards(restarted).Count() == 3, "type filter shows matching cards in collapsed groups");
        filter.Items[0].PerformClick();
        Get<Button>(restarted, "_favoriteButton").PerformClick();
        Check(CardAccount(Cards(restarted).Single()).Id == b.Id, "favorites view includes a card in a collapsed group");
        Get<Button>(restarted, "_allButton").PerformClick();
        Check(WorkHeading().Text.StartsWith("+"), "returning to all entries restores group collapse state");
        Exit(restarted);

        restarted = CreateForm(folder);
        restarted.Show();
        list = Get<FlowLayoutPanel>(restarted, "_cards");
        Check(WorkHeading().Text.StartsWith("+") && Cards(restarted).Count() == 1, "group collapse persists across app restart");
        heading = WorkHeading();
        heading.Focus();
        PressSearchKey(heading, Keys.Enter);
        Check(WorkHeading().Text.StartsWith("-") && Cards(restarted).Select(CardAccount).Select(account => account.Id).SequenceEqual(new[] { secret.Id, b.Id, a.Id }),
            "keyboard Enter expands the focused group and preserves card order");
        Check(ReadClipboard() == b.Secret && vaultBytes.SequenceEqual(File.ReadAllBytes(privateFile)) && ordinaryBytes.SequenceEqual(File.ReadAllBytes(ordinaryFile)),
            "fold and search operations leave clipboard and both credential files intact");
        Exit(restarted);
    }
}
