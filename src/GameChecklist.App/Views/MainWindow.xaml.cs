using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using GameChecklist.App.Helpers;
using GameChecklist.App.ViewModels;

namespace GameChecklist.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _isSwitchingMode;
    private bool _isWindowReady;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        LocationChanged += OnBoundsChanged;
        SizeChanged += OnBoundsChanged;
        StateChanged += OnWindowStateChanged;
        Closing += OnClosing;
        PreviewKeyDown += OnPreviewKeyDown;

        ApplyInitialModeAndBounds();
    }

    private void ApplyInitialModeAndBounds()
    {
        _isSwitchingMode = true;
        Topmost = _viewModel.IsAlwaysOnTop;
        ApplyWindowModeLayout(_viewModel.IsMiniMode, saveCurrentFirst: false);
        _isSwitchingMode = false;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        WindowOpacityHelper.ApplyOpacity(this, _viewModel.WindowOpacity);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isWindowReady = true;
        UpdateMaximizeButtonGlyph();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.IsAlwaysOnTop):
                Topmost = _viewModel.IsAlwaysOnTop;
                break;

            case nameof(MainViewModel.WindowOpacity):
                WindowOpacityHelper.ApplyOpacity(this, _viewModel.WindowOpacity);
                break;

            case nameof(MainViewModel.IsMiniMode):
                ApplyWindowModeLayout(_viewModel.IsMiniMode, saveCurrentFirst: true);
                break;
        }
    }

    private void ApplyWindowModeLayout(bool toMiniMode, bool saveCurrentFirst)
    {
        _isSwitchingMode = true;
        try
        {
            if (saveCurrentFirst && _isWindowReady)
            {
                var bounds = WindowState == WindowState.Maximized
                    ? RestoreBounds
                    : new Rect(Left, Top, Width, Height);
                _viewModel.UpdateWindowBounds(!toMiniMode, bounds.Left, bounds.Top, bounds.Width, bounds.Height);
            }

            if (toMiniMode && WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
            }

            AppWindowChrome.CaptionHeight = toMiniMode ? 32 : 36;

            if (toMiniMode)
            {
                MinWidth = 280;
                MinHeight = 320;
                var clamped = ScreenBoundsHelper.ClampToVirtualScreen(
                    _viewModel.Settings.MiniLeft,
                    _viewModel.Settings.MiniTop,
                    _viewModel.Settings.MiniWidth,
                    _viewModel.Settings.MiniHeight,
                    MinWidth,
                    MinHeight);
                Left = clamped.Left;
                Top = clamped.Top;
                Width = clamped.Width;
                Height = clamped.Height;
            }
            else
            {
                MinWidth = 760;
                MinHeight = 500;
                var clamped = ScreenBoundsHelper.ClampToVirtualScreen(
                    _viewModel.Settings.NormalLeft,
                    _viewModel.Settings.NormalTop,
                    _viewModel.Settings.NormalWidth,
                    _viewModel.Settings.NormalHeight,
                    MinWidth,
                    MinHeight);
                Left = clamped.Left;
                Top = clamped.Top;
                Width = clamped.Width;
                Height = clamped.Height;
            }
        }
        finally
        {
            _isSwitchingMode = false;
        }
    }

    private void OnBoundsChanged(object? sender, EventArgs e)
    {
        if (!_isWindowReady || _isSwitchingMode || WindowState != WindowState.Normal)
        {
            return;
        }

        _viewModel.UpdateWindowBounds(_viewModel.IsMiniMode, Left, Top, Width, Height);
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            RootBorder.Margin = new Thickness(7);
            RootBorder.BorderThickness = new Thickness(0);
        }
        else
        {
            RootBorder.Margin = new Thickness(0);
            RootBorder.BorderThickness = new Thickness(1);
        }
        UpdateMaximizeButtonGlyph();
    }

    private void UpdateMaximizeButtonGlyph()
    {
        if (MaximizeButton is not null)
        {
            MaximizeButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_isWindowReady)
        {
            var bounds = WindowState == WindowState.Maximized
                ? RestoreBounds
                : new Rect(Left, Top, Width, Height);
            _viewModel.UpdateWindowBounds(_viewModel.IsMiniMode, bounds.Left, bounds.Top, bounds.Width, bounds.Height);
        }

        _viewModel.FlushSaveNow();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.F)
        {
            if (!_viewModel.IsMiniMode && SearchBox.IsVisible)
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
            }
        }
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.M)
        {
            _viewModel.IsMiniMode = !_viewModel.IsMiniMode;
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.T)
        {
            _viewModel.IsAlwaysOnTop = !_viewModel.IsAlwaysOnTop;
            e.Handled = true;
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e)
        => Close();
}
