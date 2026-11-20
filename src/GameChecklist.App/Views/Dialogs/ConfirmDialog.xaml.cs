using System.Windows;

namespace GameChecklist.App.Views.Dialogs;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog(string title, string message, bool isInfoOnly = false)
    {
        InitializeComponent();
        Title = title;
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;

        if (isInfoOnly)
        {
            CancelButton.Visibility = Visibility.Collapsed;
            ConfirmButton.SetResourceReference(ContentProperty, "Str_OK");
            ConfirmButton.SetResourceReference(StyleProperty, "PrimaryButtonStyle");
        }
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
