using System.Windows;

namespace GameChecklist.App.Views.Dialogs;

public partial class InputPromptDialog : Window
{
    public string ResultText { get; private set; } = string.Empty;

    public InputPromptDialog(string title, string prompt, string initialValue = "")
    {
        InitializeComponent();
        Title = title;
        TitleTextBlock.Text = title;
        PromptTextBlock.Text = prompt;
        InputTextBox.Text = initialValue;

        Loaded += (_, _) =>
        {
            InputTextBox.Focus();
            InputTextBox.SelectAll();
        };
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        var value = InputTextBox.Text.Trim();
        if (string.IsNullOrEmpty(value))
        {
            InputTextBox.Focus();
            return;
        }

        ResultText = value;
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
