using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using MediaPlayer = LibVLCSharp.Shared.MediaPlayer;

namespace Atlas.Camera;

static class Program
{
    /// <summary>
    /// One small window showing one camera. What to show comes as one line on the input, so the password is never on a
    /// command line. Further lines move the window; when ATLAS goes away the input ends and the window closes.
    /// </summary>
    [STAThread] static void Main()
    {
        // A window program has no console, so its code page can't be set; the input is read as it comes instead.
        if (!Console.IsInputRedirected) return;
        var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        if (input.ReadLine() is not { } first) return;
        try { Run(input, first); }
        catch (Exception x) { Console.Out.WriteLine("crash " + x.GetType().Name + ": " + x.Message); Console.Out.Flush(); Environment.ExitCode = 1; }
    }

    static void Run(StreamReader input, string first)
    {
        using var json = JsonDocument.Parse(first); var e = json.RootElement; string S(string n) => e.TryGetProperty(n, out var v) ? v.GetString() ?? "" : "";
        LibVLCSharp.Shared.Core.Initialize();
        var app = new Application(); app.Run(new CameraWindow(input, S("title"), S("url"), S("user"), S("password")));
    }
}

sealed class CameraWindow : Window
{
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(nint window, uint affinity);
    const uint ExcludeFromCapture = 0x11;

    // No logging: a log would hold the camera's address.
    readonly LibVLC _vlc = new("--quiet", "--rtsp-tcp", "--network-caching=400", "--no-video-title-show", "--no-snapshot-preview");
    readonly MediaPlayer _player; readonly VideoView _view = new(); readonly TextBlock _say = new() { Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new(10, 0, 10, 0) };
    readonly Button _sound = new() { Content = "Sesi aç", Padding = new(10, 2, 10, 2), Margin = new(6) };
    readonly DispatcherTimer _again = new() { Interval = TimeSpan.FromSeconds(5) };
    readonly StreamReader _input; readonly string _url, _user, _password; bool _muted = true, _seen, _closing;

    public CameraWindow(StreamReader input, string title, string url, string user, string password)
    {
        _input = input; (_url, _user, _password) = (url, user, password); Title = "ATLAS Kamera - " + title; Topmost = true; Background = Brushes.Black; Small();
        var bar = new DockPanel { Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x0F, 0x11)) }; DockPanel.SetDock(_sound, Dock.Right); bar.Children.Add(_sound); bar.Children.Add(_say);
        var all = new DockPanel(); DockPanel.SetDock(bar, Dock.Bottom); all.Children.Add(bar); all.Children.Add(_view); Content = all;
        _player = new(_vlc) { Mute = true };
        // The sound starts off: the microphone would take the room the camera is in for the owner talking.
        _sound.Click += (_, _) => { _muted = !_muted; _player.Mute = _muted; _sound.Content = _muted ? "Sesi aç" : "Sesi kapat"; };
        // The player's events come on its own thread, which must not be used to steer it.
        _player.Vout += (_, a) => { if (a.Count > 0) Later(() => { _seen = true; _player.Mute = _muted; _say.Text = "Canlı"; Tell("playing"); }); };
        _player.EncounteredError += (_, _) => Later(Lost); _player.EndReached += (_, _) => Later(Lost);
        _again.Tick += (_, _) => { _again.Stop(); Play(); };
        SourceInitialized += (_, _) => SetWindowDisplayAffinity(new WindowInteropHelper(this).Handle, ExcludeFromCapture);
        _view.Loaded += (_, _) => { if (_view.MediaPlayer != null) return; _view.MediaPlayer = _player; Play(); };
        Closed += (_, _) => { _closing = true; _again.Stop(); _view.MediaPlayer = null; _player.Dispose(); _vlc.Dispose(); };
        new Thread(Listen) { IsBackground = true }.Start();
    }

    void Later(Action a) => Dispatcher.BeginInvoke(() => { if (!_closing) a(); });
    static void Tell(string word) { try { Console.Out.WriteLine(word); Console.Out.Flush(); } catch (IOException) { } }

    void Play()
    {
        _say.Text = _seen ? "Yeniden bağlanıyor…" : "Bağlanıyor…";
        using var media = new Media(_vlc, new Uri(_url));
        if (_user.Length > 0) media.AddOption(":rtsp-user=" + _user);
        if (_password.Length > 0) media.AddOption(":rtsp-pwd=" + _password);
        _player.Play(media);
    }
    void Lost() { _say.Text = "Görüntü yok. 5 saniye sonra yeniden denenecek."; if (!_seen) Tell("error"); _again.Stop(); _again.Start(); }

    /// <summary>Bottom right of the screen, above the taskbar.</summary>
    void Place(double width) { WindowState = WindowState.Normal; Width = width; Height = width * 9 / 16 + 70; var area = SystemParameters.WorkArea; Left = area.Right - Width - 12; Top = area.Bottom - Height - 12; }
    void Small() => Place(480);
    void Big() => Place(Math.Min(1280, SystemParameters.WorkArea.Width * 0.75));

    void Listen()
    {
        while (_input.ReadLine() is { } line && line != "close")
            Later(() => { if (line == "big") Big(); else if (line == "small") Small(); else if (line == "show") { if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); } });
        Later(Close);
    }
}
