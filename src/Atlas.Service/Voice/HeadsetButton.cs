using System.Runtime.InteropServices;
using Atlas.Service;

namespace Atlas.Voice;

/// <summary>The button on a Bluetooth headset reaches Windows as the Play/Pause key, microphone open or not. While a headset is
/// connected the key is mine; otherwise it is given back, so it pauses music as usual. A keyboard's Play/Pause is the same key
/// to Windows, so it does the same during that time.</summary>
public sealed class HeadsetButton : IDisposable
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32.dll", EntryPoint = "PeekMessageW")] static extern bool PeekMessage(out MSG m, nint h, uint a, uint b, uint remove);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public nint H; public uint M; public nint W, L; public uint T; public int X, Y; }
    const uint PlayPause = 0xB3, NoRepeat = 0x4000, Hotkey = 0x312;

    readonly Action _pressed; readonly Thread _t; volatile bool _want, _gone;

    public HeadsetButton(Action pressed) { _pressed = pressed; _t = new(Run) { IsBackground = true, Name = "headset button" }; _t.Start(); }

    /// <summary>Whether the key should be mine now.</summary>
    public void Want(bool on) => _want = on;

    /// <summary>Only with a Bluetooth headset connected, and unless the owner turned it off.</summary>
    public static bool Wanted(string setting, bool headset) => setting != "off" && headset;

    void Run()
    {
        // A key belongs to the thread that asked for it, so asking, hearing and giving back all happen here.
        var mine = false; var refused = false;
        while (!_gone)
        {
            try
            {
                if (_want && !mine)
                {
                    mine = RegisterHotKey(0, 1, NoRepeat, PlayPause);
                    if (mine) Log.Info("headset button: listening"); else if (!refused) Log.Info("headset button: another application holds the Play/Pause key");
                    refused = !mine;
                }
                else if (!_want && mine) { UnregisterHotKey(0, 1); mine = false; Log.Info("headset button: given back"); }
                while (PeekMessage(out var m, 0, 0, 0, 1)) if (m.M == Hotkey && mine) _pressed();
            }
            catch (Exception e) { Log.Error("headset button", e); }
            Thread.Sleep(80);
        }
        if (mine) UnregisterHotKey(0, 1);
    }

    public void Dispose() { _gone = true; _t.Join(500); }
}
