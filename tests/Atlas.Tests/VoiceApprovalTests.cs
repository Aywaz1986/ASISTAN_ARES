using Atlas.Service;

namespace Atlas.Tests;

public class VoiceApprovalTests
{
    [Theory]
    [InlineData("Onayla.", "approve")] [InlineData("Atlas onayla", "approve")] [InlineData("Tamam, onayla", "approve")] [InlineData("Onayla onayla", "approve")]
    [InlineData("Evet onaylıyorum, devam et", "approve")] [InlineData("Onaylayın", "approve")] [InlineData("Onay", "approve")]
    [InlineData("Hayır onaylama", "decline")] [InlineData("İptal et", "decline")] [InlineData("Atlas, reddet", "decline")]
    [InlineData("tamam", null)] [InlineData("onay kutusunu kapat", null)] [InlineData("iptal ettiğim toplantı", null)]
    public void A_short_spoken_answer_is_understood(string said, string? meant) => Assert.Equal(meant, Assistant.Answering(said));
}

public class SpokenAndHeardTests
{
    [Theory]
    [InlineData("Evet?", "approve")] [InlineData("evet, evet", "approve")] [InlineData("Evet Atlas", "approve")] [InlineData("Tamam evet", "approve")]
    [InlineData("Evet, yap", "approve")] [InlineData("Onaylıyorum, teşekkürler", "approve")] [InlineData("onayliyorum", "approve")] [InlineData("Onaylı yorum", "approve")]
    [InlineData("Kabul ediyorum", "approve")] [InlineData("İzin veriyorum.", "approve")] [InlineData("Onay veriyorum efendim", "approve")]
    [InlineData("Hayır, istemiyorum", "decline")] [InlineData("Olmaz", "decline")] [InlineData("Vazgeç", "decline")]
    [InlineData("olur", null)] [InlineData("evet ama yarın", null)] [InlineData("evet hayır", null)]
    public void More_ways_of_answering_are_understood(string said, string? meant) => Assert.Equal(meant, Atlas.Service.Assistant.Answering(said));

    [Theory] [InlineData("Adlas, saat kaç", true)] [InlineData("Atlaz", true)] [InlineData("Etlas", true)] [InlineData("atla ve geç", false)] [InlineData("at last", false)]
    public void Near_spellings_of_the_name_are_accepted(string heard, bool called) => Assert.Equal(called, Atlas.Voice.Conversation.Called(heard));

    [Fact] public void A_quiet_microphone_is_made_louder_but_never_past_full()
    {
        var g = new Atlas.Voice.Gain(); var quiet = new float[] { .02f, -.02f }; g.Apply(quiet, 8); Assert.Equal(.16f, quiet[0], 3);
        var loud = new float[] { .9f, -.9f }; g.Apply(loud, 8); Assert.Equal(.9f, loud[0], 3);
    }

    [Fact] public void A_higher_level_wakes_more_easily()
    {
        Assert.True(Atlas.Voice.Ears.Wakes(2).Sure < Atlas.Voice.Ears.Wakes(1).Sure); Assert.True(Atlas.Voice.Ears.Wakes(1).Sure < Atlas.Voice.Ears.Wakes(0).Sure);
        Assert.Equal(1, Atlas.Voice.Ears.LevelOf("high"));
    }

    [Fact] public void A_connected_headset_comes_before_the_chosen_device()
    {
        List<Atlas.Voice.Endpoint> here = [new("usb", "USB Mic", false), new("bt", "Headset (X Hands-Free)", true)];
        Assert.Equal("bt", Atlas.Voice.Route.Pick(here, "usb", true)); Assert.Equal("usb", Atlas.Voice.Route.Pick(here, "usb", false));
        Assert.Equal("usb", Atlas.Voice.Route.Pick([here[0]], "usb", true)); Assert.True(Atlas.Voice.Route.Bluetooth("Kulaklık", "BTHHFENUM", ""));
    }
}

public class VoicePhraseTests
{
    [Theory]
    [InlineData("Evet onaylıyorum", true)] [InlineData("Atlas, evet, onaylıyorum.", true)] [InlineData("evet onayliyorum devam et", true)]
    [InlineData("evet", false)] [InlineData("onaylıyorum", false)] [InlineData("onayla", false)] [InlineData("evet onaylamıyorum", false)] [InlineData("evet onaylıyorum ya da hayır deyin", false)]
    public void The_whole_sentence_is_needed(string said, bool enough) => Assert.Equal(enough, Assistant.SaidPhrase(said));

    [Theory]
    [InlineData("mail.send", "evet onaylıyorum", false, "screen")] [InlineData("mail.send", "evet onaylıyorum", true, null)] [InlineData("mail.send", "onayla", true, "phrase")]
    [InlineData("video.publish", "evet onaylıyorum", true, null)] [InlineData("money.spend", "evet onaylıyorum", true, "screen")] [InlineData("files.delete", "evet onaylıyorum", true, "screen")]
    [InlineData("deal.accept", "evet onaylıyorum", true, "screen")] [InlineData("command.run", "evet onaylıyorum", true, "screen")] [InlineData("grant.write", "evet onaylıyorum", true, "screen")]
    [InlineData("input.act", "onayla", false, null)]
    public void Only_the_owners_setting_lets_a_voice_approve(string capability, string said, bool on, string? refusal) => Assert.Equal(refusal, Assistant.Refusal(capability, said, on));
}
