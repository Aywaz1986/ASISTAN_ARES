using Itachi.Service;

namespace Itachi.Tests;

public class VoiceApprovalTests
{
    [Theory]
    [InlineData("Onayla.", "approve")] [InlineData("Atlas onayla", "approve")] [InlineData("Tamam, onayla", "approve")] [InlineData("Onayla onayla", "approve")]
    [InlineData("Evet onaylıyorum, devam et", "approve")] [InlineData("Onaylayın", "approve")] [InlineData("Onay", "approve")]
    [InlineData("Hayır onaylama", "decline")] [InlineData("İptal et", "decline")] [InlineData("Atlas, reddet", "decline")]
    [InlineData("tamam", null)] [InlineData("onay kutusunu kapat", null)] [InlineData("iptal ettiğim toplantı", null)]
    public void A_short_spoken_answer_is_understood(string said, string? meant) => Assert.Equal(meant, Assistant.Answering(said));
}
