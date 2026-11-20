using System.Windows;
using GameChecklist.App.Services;
using GameChecklist.App.ViewModels;
using GameChecklist.App.Views;
using GameChecklist.Core.Services;

namespace GameChecklist.App;

public partial class App : Application
{
    private MainViewModel? _mainViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var storage = new PortableStorageService();
        var settingsResult = storage.LoadSettings();
        var checklistsResult = storage.LoadChecklists();

        var appearance = new AppearanceManager();
        appearance.InitializeFromAppResources(settingsResult.Data.Theme, settingsResult.Data.Language);

        MainWindow? mainWindow = null;
        var dialogService = new WindowDialogService(() => mainWindow, appearance);

        _mainViewModel = new MainViewModel(
            storage,
            appearance,
            dialogService,
            checklistsResult.Data,
            settingsResult.Data,
            recoveredBackup: checklistsResult.RecoveredFromBackup || settingsResult.RecoveredFromBackup);

        mainWindow = new MainWindow(_mainViewModel);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _mainViewModel?.FlushSaveNow();
        base.OnExit(e);
    }
}
