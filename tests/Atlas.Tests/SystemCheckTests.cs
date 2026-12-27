using Atlas.Core;
using Atlas.Service;

namespace Atlas.Tests;

public sealed class SystemCheckTests
{
    static readonly Machine Ready = new(22631, true, ["NVIDIA GeForce RTX 4060"], "NVIDIA GeForce RTX 4060", 8, "560.94", true, false, true, true, true, 1, 1, true, true, true, true, true, true, 100, Espeak: true, VoiceHere: true);
    static readonly Machine Bare = new(17000, false, ["AMD Radeon RX 6600"], null, 0, null, false, false, false, false, false, 0, 0, false, false, false, false, false, false, 1, Winget: false);
    static Check One(Machine m, string name) => SystemCheck.Judge(m).Single(c => c.Name == name);

    [Fact] public void A_ready_PC_has_nothing_missing() => Assert.All(SystemCheck.Judge(Ready), c => Assert.Equal("ok", c.State));

    [Fact] public void A_PC_without_NVIDIA_is_offered_hearing_on_the_processor()
    {
        Assert.Equal("part:hearing.cpu", One(Bare, "Offline hearing").Action); Assert.Equal("missing", One(Bare, "Microphone").State);
        Assert.Equal("part:hearing", One(Ready with { HearingCard = false }, "Offline hearing").Action);
    }

    [Fact] public void What_can_be_installed_or_tried_has_a_button_that_does_it()
    {
        Assert.Equal("winget:Microsoft.VCRedist.2015+.x64", One(Bare, "Microsoft Visual C++ runtime").Action); Assert.Equal("winget:Gyan.FFmpeg", One(Bare, "FFmpeg").Action);
        Assert.Equal("try:gemini", One(Ready, "Gemini key").Action); Assert.Equal("page:AI", One(Bare, "Gemini key").Action);
        Assert.Equal("optional", One(Ready with { AppControl = true }, "Smart App Control").State);
    }

    [Fact] public void Helper_programs_and_the_Turkish_voice_are_listed()
    {
        Assert.Equal("optional", One(Ready with { Espeak = false }, "eSpeak NG").State); Assert.Equal("missing", One(Ready with { Espeak = false, Voice = "piper:fettah" }, "eSpeak NG").State);
        Assert.Equal("part:voice.tr.fettah", One(Ready with { Voice = "piper:fettah", VoiceHere = false }, "Natural Turkish voice").Action);
        Assert.Equal("part:voice.tr", One(Ready with { Voice = "atlas:2", VoiceHere = false }, "Natural Turkish voice").Action);
        Assert.Equal("Helper programs", One(Bare, "FFmpeg").Group);
    }

    [Fact] public void A_card_whose_driver_is_silent_is_reported() => Assert.Equal("missing", One(Ready with { Nvidia = null }, "NVIDIA driver").State);

    [Fact] public void Every_sentence_on_the_page_has_a_Turkish_one()
    {
        var all = new[] { Ready, Bare, Ready with { AppControl = true }, Ready with { Nvidia = null }, Ready with { HearingCard = false, HearingCpu = true } }.SelectMany(SystemCheck.Judge);
        var words = all.SelectMany(c => new[] { c.Group, c.Note, c.Button, c.Name is "FFmpeg" or "Internet" or "eSpeak NG" ? "" : c.Name }).Where(s => s.Length > 0 && s is not ("Windows Update" or "Microsoft Visual C++ runtime"));
        Assert.Empty(words.Where(s => !L.Turkish.ContainsKey(s)).Distinct());
    }
}
