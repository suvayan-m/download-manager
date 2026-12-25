#nullable disable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AuroraDM;

public sealed class SiteLoginsResult
{
    public string Command;   // "add" or "edit"; the main page opens the login editor
    public string LoginId;   // login to edit
}

public sealed class SiteLoginInput
{
    public string Url, User, Password;
}

public sealed class SiteLoginRowVm
{
    public string Id;
    public string Display;
    public override string ToString() => Display ?? Id;
}

// Site Logins list and Site login editor dialogs.
public static partial class Dialogs
{
    public static async Task<SiteLoginInput> SiteLoginEditorAsync(Window owner, SiteLoginService service, SiteLogin existing)
    {
        TextBox tbUrl = new TextBox
        {
            Text = existing?.UrlPrefix ?? "",
            PlaceholderText = "https://example.com/files/",
            MaxLength = SiteLoginService.MaxUrlLength,
        };
        TextBox tbUser = new TextBox
        {
            Text = existing?.User ?? "",
            PlaceholderText = "User name",
            MaxLength = SiteLoginService.MaxUserLength,
        };
        PasswordBox pbPassword = new PasswordBox
        {
            Password = existing?.Password ?? "",
            PlaceholderText = "Password",
            MaxLength = SiteLoginService.MaxPasswordLength,
        };
        TextBlock hint = new TextBlock
        {
            Text = "Enter the site address (URL) where the login applies, including the folder. The longest matching address is used for each download. Passwords are saved in the local state.xml file.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        TextBlock error = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 460 };
        panel.Children.Add(Row("Site address (URL):", tbUrl, 160));
        panel.Children.Add(Row("User name:", tbUser, 160));
        panel.Children.Add(Row("Password:", pbPassword, 160));
        panel.Children.Add(hint);
        panel.Children.Add(error);

        ContentDialog d = MakeDialog(owner, "Site login", "Save");
        d.Content = panel;
        SiteLoginInput result = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            string url = (tbUrl.Text ?? "").Trim();
            string user = (tbUser.Text ?? "").Trim();
            string password = pbPassword.Password ?? "";
            string err = service.Validate(url, user, password, existing?.Id);
            if (err != null)
            {
                error.Text = err;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            result = new SiteLoginInput { Url = url, User = user, Password = password };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? result : null;
    }

    // Site Logins list. Add and Edit close the dialog and return a command, so the
    // main page can open the Site login editor without stacking ContentDialogs.
    public static async Task<SiteLoginsResult> SiteLoginsAsync(Window owner, DownloadEngine engine)
    {
        ObservableCollection<SiteLoginRowVm> rows = new ObservableCollection<SiteLoginRowVm>();
        ListView list = new ListView
        {
            ItemsSource = rows,
            DisplayMemberPath = "Display",
            SelectionMode = ListViewSelectionMode.Single,
            Height = 200,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);

        TextBlock empty = new TextBlock
        {
            Text = "No site logins yet.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            Visibility = Visibility.Collapsed,
        };
        Button btnAdd = new Button { Content = "Add login...", Padding = new Thickness(10, 4, 10, 4) };
        Button btnEdit = new Button { Content = "Edit...", Padding = new Thickness(10, 4, 10, 4) };
        Button btnDelete = new Button { Content = "Delete login", Padding = new Thickness(10, 4, 10, 4) };
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        buttons.Children.Add(btnAdd);
        buttons.Children.Add(btnEdit);
        buttons.Children.Add(btnDelete);

        TextBlock hint = new TextBlock
        {
            Text = "Site logins give a user name and password for protected sites. Aurora Download Manager uses the login with the longest matching site address. For example, https://example.com/files/ applies to files under that folder. Passwords are stored in the local state.xml file.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        TextBlock status = new TextBlock
        {
            Text = "",
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 34,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 510 };
        panel.Children.Add(hint);
        panel.Children.Add(list);
        panel.Children.Add(empty);
        panel.Children.Add(buttons);
        panel.Children.Add(status);

        ContentDialog d = new ContentDialog
        {
            XamlRoot = owner.Content.XamlRoot,
            RequestedTheme = AppTheme.CurrentElementTheme,
            Title = "Site Logins",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close,
            Content = panel,
        };
        AppTheme.ApplyAccentButtonResources(d);

        string selectedId = null;
        SiteLoginsResult result = null;

        void UpdateButtons()
        {
            SiteLoginRowVm row = list.SelectedItem as SiteLoginRowVm;
            bool has = row != null;
            btnEdit.IsEnabled = has;
            btnDelete.IsEnabled = has;
        }

        void RefreshList(string selectId)
        {
            List<SiteLogin> logins = engine.SiteLogins.All();
            rows.Clear();
            SiteLoginRowVm match = null;
            foreach (SiteLogin login in logins)
            {
                SiteLoginRowVm row = new SiteLoginRowVm
                {
                    Id = login.Id,
                    Display = login.UrlPrefix + "  -  " + login.User,
                };
                rows.Add(row);
                if (login.Id == selectId) match = row;
            }
            if (match == null && rows.Count > 0) match = rows[0];
            list.SelectedItem = match;
            selectedId = match?.Id;
            empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            list.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            UpdateButtons();
        }

        list.SelectionChanged += (s, e) =>
        {
            SiteLoginRowVm row = list.SelectedItem as SiteLoginRowVm;
            selectedId = row?.Id;
            UpdateButtons();
        };

        btnAdd.Click += (s, e) =>
        {
            result = new SiteLoginsResult { Command = "add" };
            d.Hide();
        };
        btnEdit.Click += (s, e) =>
        {
            if (string.IsNullOrEmpty(selectedId)) return;
            result = new SiteLoginsResult { Command = "edit", LoginId = selectedId };
            d.Hide();
        };
        btnDelete.Click += (s, e) =>
        {
            SiteLogin login = engine.SiteLogins.Find(selectedId);
            if (login == null) return;
            string name = login.UrlPrefix;
            if (engine.SiteLogins.Delete(login.Id))
            {
                RefreshList(null);
                status.Text = "Login for \"" + name + "\" deleted.";
            }
        };

        RefreshList(null);
        await d.ShowAsync();
        return result;
    }
}
