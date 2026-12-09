using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace MedView.App.Services;

public interface IDialogService
{
    string? PickOpenFile(string title, string filter);

    string? PickSaveFile(string title, string filter, string defaultFileName);

    string? PromptText(string title, string prompt, string defaultText = "");

    void ShowWarning(string title, string message);
}

public sealed class WpfDialogService : IDialogService
{
    public string? PickOpenFile(string title, string filter)
    {
        var dlg = new OpenFileDialog { Title = title, Filter = filter };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? PickSaveFile(string title, string filter, string defaultFileName)
    {
        var dlg = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = defaultFileName,
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? PromptText(string title, string prompt, string defaultText = "")
    {
        var box = new TextBox { Text = defaultText, Margin = new Thickness(0, 6, 0, 12) };
        var ok = new Button { Content = "OK", IsDefault = true, Width = 75, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Width = 75 };

        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        btnRow.Children.Add(ok);
        btnRow.Children.Add(cancel);

        var root = new StackPanel { Margin = new Thickness(14) };
        root.Children.Add(new TextBlock { Text = prompt });
        root.Children.Add(box);
        root.Children.Add(btnRow);

        var dialog = new Window
        {
            Title = title,
            Width = 340,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Content = root,
            Owner = Application.Current?.MainWindow,
        };
        ok.Click += (_, _) => dialog.DialogResult = true;
        box.SelectAll();
        box.Focus();

        return dialog.ShowDialog() == true ? box.Text : null;
    }

    public void ShowWarning(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
}
