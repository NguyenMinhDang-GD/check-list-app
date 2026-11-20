using System.Windows;
using GameChecklist.App.Services;
using GameChecklist.App.ViewModels;

namespace GameChecklist.App.Views.Dialogs;

public partial class BulkPasteDialog : Window
{
    public BulkPasteViewModel ViewModel { get; }
    public BulkPasteSubmission? Submission { get; private set; }

    public BulkPasteDialog(AppearanceManager appearance, string currentCategoryName, int startNumber = 1)
    {
        InitializeComponent();
        ViewModel = new BulkPasteViewModel(appearance, currentCategoryName, startNumber);
        DataContext = ViewModel;
        Loaded += (_, _) => PasteTextBox.Focus();
    }

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.CanImport)
        {
            return;
        }

        Submission = new BulkPasteSubmission(ViewModel.ParseResult);
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
