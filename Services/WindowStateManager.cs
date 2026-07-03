using System.IO;
using System.Text.Json;

namespace MirrorCam.Services;

public sealed class WindowStateManager
{
    private readonly string _settingsPath;

    public WindowStateManager()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "MirrorCam");
        Directory.CreateDirectory(folder);
        _settingsPath = Path.Combine(folder, "window.json");
    }

    public void Save(double left, double top, double width, double height)
    {
        var state = new WindowState
        {
            Left = left,
            Top = top,
            Width = width,
            Height = height
        };

        try
        {
            var json = JsonSerializer.Serialize(state);
            File.WriteAllText(_settingsPath, json);
        }
        catch
        {
        }
    }

    public WindowState? Load()
    {
        try
        {
            if (!File.Exists(_settingsPath)) return null;
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<WindowState>(json);
        }
        catch
        {
            return null;
        }
    }
}

public class WindowState
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}
