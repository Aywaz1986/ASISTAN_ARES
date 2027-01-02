using Atlas.Core;
using Atlas.Core.Mind;
using Xunit;

namespace Atlas.Tests;

public sealed class CameraTests
{
    [Theory]
    [InlineData("kızımın kamerasını aç", "camera.open", "kızımın")]
    [InlineData("Atlas, kızımın kamerasını aç.", "camera.open", "kızımın")]
    [InlineData("kamerayı aç", "camera.open", null)]
    [InlineData("salon kamerasını göster", "camera.open", "salon")]
    [InlineData("kızımın kamerasına bağlan", "camera.open", "kızımın")]
    [InlineData("kamerayı kapat", "camera.close", null)]
    [InlineData("kızımın kamerasını kapat", "camera.close", "kızımın")]
    [InlineData("kamerayı büyüt", "camera.size", null)]
    [InlineData("kamerayı küçült", "camera.size", null)]
    public void Camera_sentences_are_commands(string said, string intent, string? name)
    {
        var i = Router.Read(said);
        Assert.Equal(intent, i?.Name); Assert.Equal(name, i!.Slots.GetValueOrDefault("name"));
    }

    [Theory]
    [InlineData("kamera uygulamasını aç")]
    [InlineData("bilgisayar kamerasını aç")]
    public void The_computers_own_camera_is_not_a_home_camera(string said) => Assert.False(Router.Read(said)?.Name.StartsWith("camera.") == true);

    [Fact]
    public void A_bare_address_is_a_Tapo_stream()
    {
        var s = Cameras.Stream("192.168.1.25");
        Assert.Equal("rtsp://192.168.1.25:554/stream1", s.Url); Assert.Null(s.Wrong);
    }

    [Fact]
    public void A_name_and_password_in_the_line_are_taken_out_of_it()
    {
        var s = Cameras.Stream("rtsp://ev:a@b%21@192.168.1.30:554/canli");
        Assert.Equal("rtsp://192.168.1.30:554/canli", s.Url); Assert.Equal("ev", s.User); Assert.Equal("a@b!", s.Password);
    }

    [Theory]
    [InlineData("rtsp://8.8.8.8:554/x")]
    [InlineData("rtsp://kamera.example.com/x")]
    [InlineData("rtsp://134744072/x")]
    [InlineData("http://192.168.1.25/x")]
    [InlineData("file:///C:/a.mp4")]
    [InlineData("C:\\a.mp4")]
    [InlineData("rtsp://192.168.1.25/x :sout=file")]
    [InlineData("")]
    public void Only_a_camera_stream_in_the_home_is_accepted(string typed) { var s = Cameras.Stream(typed); Assert.Null(s.Url); Assert.NotNull(s.Wrong); }

    [Theory]
    [InlineData("kızımın", "Kızım")]
    [InlineData("salon", "Salon kamerası")]
    public void The_camera_named_is_the_one_meant(string said, string name) =>
        Assert.Equal(name, Cameras.Pick([new("Kızım", "a"), new("Salon kamerası", "b")], said)?.Name);

    [Fact]
    public void With_several_cameras_an_unclear_name_picks_none()
    {
        Camera[] two = [new("Kızım", "a"), new("Salon", "b")];
        Assert.Null(Cameras.Pick(two, null)); Assert.Null(Cameras.Pick(two, "bahçe"));
        Assert.Equal("Kızım", Cameras.Pick([two[0]], null)?.Name);
    }
}

public sealed class CameraControlTests
{
    [Theory]
    [InlineData("kamerayı sağa çevir", "camera.move", "sağa")]
    [InlineData("kamerayı sola döndür", "camera.move", "sola")]
    [InlineData("kamera yukarı", "camera.move", "yukarı")]
    [InlineData("kızımın kamerasını biraz aşağı çevir", "camera.move", "aşağı")]
    public void Turning_is_a_command(string said, string intent, string dir)
    {
        var i = Router.Read(said);
        Assert.Equal(intent, i?.Name); Assert.Equal(dir, i!.Slots["dir"]);
    }

    [Theory]
    [InlineData("kamerayı yakınlaştır", "in")]
    [InlineData("kamerada zoom yap", "in")]
    [InlineData("kamerayı uzaklaştır", "out")]
    [InlineData("kamerayı normale döndür", "reset")]
    [InlineData("kamera normal", "reset")]
    public void Zooming_is_a_command(string said, string op)
    {
        var i = Router.Read(said);
        Assert.Equal("camera.zoom", i?.Name); Assert.Equal(op, i!.Slots["op"]);
    }

    [Fact]
    public async Task A_turn_starts_and_stops_and_the_password_is_never_sent()
    {
        var camera = new FakeCamera();
        var head = new Atlas.Service.Onvif(new HttpClient(camera), "192.168.1.25", "ev", "cok-gizli", [2020]);
        Assert.Null(await head.Turn(0.6, 0, TimeSpan.FromMilliseconds(1), default));
        Assert.Equal(["GetSystemDateAndTime", "GetCapabilities", "GetProfiles", "ContinuousMove", "Stop"], camera.Asked);
        Assert.All(camera.Sent, x => Assert.DoesNotContain("cok-gizli", x));
        // The camera named another machine; only the typed one is spoken to.
        Assert.All(camera.To, x => Assert.Equal("192.168.1.25", x.Host));
        Assert.Contains("x=\"0.6\"", camera.Sent[3]);
    }

    sealed class FakeCamera : HttpMessageHandler
    {
        public List<string> Asked = [], Sent = []; public List<Uri> To = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken c)
        {
            var sent = await request.Content!.ReadAsStringAsync(c); Sent.Add(sent); To.Add(request.RequestUri!);
            var name = System.Xml.Linq.XElement.Parse(sent).Elements().Last().Elements().First().Name.LocalName; Asked.Add(name);
            var body = name switch
            {
                "GetCapabilities" => "<t:Media><t:XAddr>http://10.9.9.9:2020/onvif/service</t:XAddr></t:Media><t:PTZ><t:XAddr>http://10.9.9.9:2020/onvif/service</t:XAddr></t:PTZ>",
                "GetProfiles" => "<m:Profiles token=\"profile_1\"><t:PTZConfiguration/></m:Profiles>",
                _ => "",
            };
            return new(System.Net.HttpStatusCode.OK) { Content = new StringContent($"<e:Envelope xmlns:e=\"http://www.w3.org/2003/05/soap-envelope\" xmlns:t=\"http://www.onvif.org/ver10/schema\" xmlns:m=\"http://www.onvif.org/ver10/media/wsdl\"><e:Body><m:R>{body}</m:R></e:Body></e:Envelope>") };
        }
    }
}
