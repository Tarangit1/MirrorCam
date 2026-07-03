using System.Windows.Media.Imaging;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;

namespace MirrorCam.Services;

public sealed class CameraService : IDisposable
{
    private VideoCapture? _capture;
    private CancellationTokenSource? _cts;
    private Task? _captureTask;
    private bool _disposed;
    private readonly object _lock = new();

    public event Action<BitmapSource>? FrameReady;

    public void Start()
    {
        lock (_lock)
        {
            if (_capture != null) return;

            _capture = new VideoCapture(0);
            if (!_capture.IsOpened())
            {
                _capture.Dispose();
                _capture = null;
                return;
            }

            _cts = new CancellationTokenSource();
            _captureTask = Task.Run(() => CaptureLoop(_cts.Token));
        }
    }

    private void CaptureLoop(CancellationToken token)
    {
        using var frame = new Mat();

        while (!token.IsCancellationRequested)
        {
            if (_capture == null || !_capture.Read(frame) || frame.Empty())
            {
                Thread.Sleep(10);
                continue;
            }

            Cv2.Flip(frame, frame, FlipMode.Y);

            try
            {
                var bitmap = frame.ToBitmapSource();
                bitmap.Freeze();
                FrameReady?.Invoke(bitmap);
            }
            catch
            {
            }

            Thread.Sleep(16);
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            _cts?.Cancel();
            _captureTask?.Wait(1000);
            _captureTask = null;
            _capture?.Dispose();
            _capture = null;
            _cts?.Dispose();
            _cts = null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
    }
}
