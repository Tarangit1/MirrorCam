using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MirrorCam.Services;

namespace MirrorCam;

public partial class MainWindow : Window
{
    private readonly CameraService _cameraService;
    private readonly HotkeyManager _hotkeyManager;
    private readonly WindowStateManager _windowStateManager;
    private string _activeHotkeyLabel = "Ctrl+Shift+M";

    public MainWindow()
    {
        InitializeComponent();

        _windowStateManager = new WindowStateManager();
        _cameraService = new CameraService();
        _hotkeyManager = new HotkeyManager();

        _cameraService.FrameReady += OnFrameReady;

        Loaded += OnLoaded;
        Closing += OnClosing;
        MouseLeftButtonDown += OnMouseLeftButtonDown;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var state = _windowStateManager.Load();
        if (state != null)
        {
            Left = state.Left;
            Top = state.Top;
            Width = state.Width;
            Height = state.Height;
        }

        _cameraService.Start();
    }

    private void OnHotkeyPressed()
    {
        if (Visibility == Visibility.Visible)
        {
            HideWindow();
        }
        else
        {
            ShowWindow();
        }
    }

    private void ShowWindow()
    {
        _cameraService.Start();
        Visibility = Visibility.Visible;
        Activate();
    }

    private void HideWindow()
    {
        _windowStateManager.Save(Left, Top, Width, Height);
        Visibility = Visibility.Hidden;
        _cameraService.Stop();
    }

    private void OnFrameReady(BitmapSource frame)
    {
        Dispatcher.BeginInvoke(() =>
        {
            CameraImage.Source = frame;
        });
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        HideWindow();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hotkeys = new (ModifierKeys Modifiers, Key Key, string Label)[]
        {
            (ModifierKeys.Control | ModifierKeys.Shift, Key.M, "Ctrl+Shift+M"),
            (ModifierKeys.Control | ModifierKeys.Alt, Key.M, "Ctrl+Alt+M"),
            (ModifierKeys.Control | ModifierKeys.Shift, Key.N, "Ctrl+Shift+N")
        };

        string? lastError = null;
        for (int i = 0; i < hotkeys.Length; i++)
        {
            var hotkey = hotkeys[i];
            try
            {
                _hotkeyManager.Register(this, hotkey.Modifiers, hotkey.Key, OnHotkeyPressed);
                _activeHotkeyLabel = hotkey.Label;

                if (i > 0)
                {
                    var preferred = hotkeys[0].Label;
                    Dispatcher.BeginInvoke(() =>
                    {
                        MessageBox.Show(
                            this,
                            $"{preferred} is busy in another app. Using {_activeHotkeyLabel} instead.",
                            "MirrorCam Shortcut",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }, DispatcherPriority.Background);
                }

                return;
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
            }
        }

        Dispatcher.BeginInvoke(() =>
        {
            MessageBox.Show(
                this,
                $"No global shortcut could be registered. Tried: {string.Join(", ", hotkeys.Select(h => h.Label))}.\n{lastError}",
                "MirrorCam Shortcut",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }, DispatcherPriority.Background);
    }

    public void ForceClose()
    {
        _windowStateManager.Save(Left, Top, Width, Height);
        _hotkeyManager.Unregister();
        _cameraService.Stop();
        Closing -= OnClosing;
        Close();
        Application.Current.Shutdown();
    }
}
