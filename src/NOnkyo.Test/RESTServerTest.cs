using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NOnkyo.ISCP;
using NOnkyo.ISCP.Command;
using NOnkyo.Web;

namespace NOnkyo.Test
{
    /// <summary>
    /// Startet den echten Server auf einem freien Port, nur der Receiver ist nachgebildet.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class RESTServerTest
    {
        private class FakeConnection : IConnection, IServiceProvider
        {
            public List<string> Sent = new List<string>();

            public event EventHandler<MessageReceivedEventArgs> MessageReceived;
            public event EventHandler ConnectionClosed { add { } remove { } }

            public Device CurrentDevice { get; } = new Device() { Model = "TX-NR509", MinVolume = 0, MaxVolume = 80 };
            public bool Connect(Device poDevice) { return true; }
            public void Disconnect() { }
            public void SendCommand(CommandBase poCommand) { this.SendPackage(poCommand.CommandMessage); }
            public void SendPackage(string psMessage) { this.Sent.Add(psMessage); }
            public void BeginSendCommand(int pnDelay) { }
            public void EndSendCommand() { }
            public void Dispose() { }

            public void Receive(string psMessage)
            {
                this.MessageReceived?.Invoke(this, new MessageReceivedEventArgs(psMessage));
            }

            public object GetService(Type poType) { return poType == typeof(IConnection) ? this : null; }
        }

        private FakeConnection moConnection;
        private RESTServer moServer;
        private HttpClient moClient;

        private static int FreePort()
        {
            var loListener = new TcpListener(IPAddress.Loopback, 0);
            loListener.Start();
            int lnPort = ((IPEndPoint)loListener.LocalEndpoint).Port;
            loListener.Stop();
            return lnPort;
        }

        [TestInitialize]
        public void Initialize()
        {
            this.moConnection = new FakeConnection();
            ContainerAccessor.Container = this.moConnection;
            this.moServer = new RESTServer();
            this.moServer.StartServer(true, FreePort());
            this.moClient = new HttpClient() { BaseAddress = new Uri(this.moServer.CurrentServerUrl) };
        }

        [TestCleanup]
        public void Cleanup()
        {
            this.moClient.Dispose();
            this.moServer.StopServer();
        }

        [TestMethod]
        public async Task StateIsJson()
        {
            CommandBase.GetCommand<Power>().Match("!1PWR01");
            CommandBase.GetCommand<MasterVolume>().Match("!1MVL1E");
            CommandBase.GetCommand<AudioMuting>().Match("!1AMT00");
            CommandBase.GetCommand<InputSelector>().Match("!1SLI26");

            Assert.AreEqual("\"ON\"", await this.moClient.GetStringAsync("api/Power/GetState"));
            Assert.AreEqual("30", await this.moClient.GetStringAsync("api/Volume/GetVolume"));
            Assert.AreEqual("80", await this.moClient.GetStringAsync("api/Volume/GetMaxVolume"));
            Assert.AreEqual("false", await this.moClient.GetStringAsync("api/AudioMuting/GetState"));
            Assert.AreEqual("\"TUNER\"", await this.moClient.GetStringAsync("api/InputSelector/GetState"));
            Assert.AreEqual(((int)EInputSelector.TUNER).ToString(), await this.moClient.GetStringAsync("api/InputSelector/GetEnumState"));
        }

        [TestMethod]
        public async Task AllSelectorsKeepPropertyNames()
        {
            using var loJson = JsonDocument.Parse(await this.moClient.GetStringAsync("api/InputSelector/AllSelectors"));
            var loFirst = loJson.RootElement[0];
            Assert.AreEqual(JsonValueKind.String, loFirst.GetProperty("DisplayName").ValueKind);
            Assert.AreEqual(JsonValueKind.Number, loFirst.GetProperty("Value").ValueKind);
        }

        [TestMethod]
        public async Task CommandsAreSent()
        {
            foreach (var lsUrl in new[] { "Power/PowerOff", "Volume/SetVolume?volume=20", "Volume/SetVolumeUp", "AudioMuting/MuteOn",
                "InputSelector/Set?selector=TUNER", "InputSelector/SetEnum?selector=" + (int)EInputSelector.TUNER, "Command/Send?command=MVLUP" })
            {
                using var loResponse = await this.moClient.GetAsync("api/" + lsUrl);
                Assert.AreEqual(HttpStatusCode.OK, loResponse.StatusCode, lsUrl);
            }
            CollectionAssert.AreEqual(new[] { "PWR00", "MVL14", "MVLUP", "AMT01", "SLI26", "SLI26", "MVLUP" }, this.moConnection.Sent);
        }

        [TestMethod]
        public async Task MissingParameterIsRejected()
        {
            using var loResponse = await this.moClient.GetAsync("api/Volume/SetVolume");
            Assert.AreEqual(HttpStatusCode.BadRequest, loResponse.StatusCode);
            Assert.IsEmpty(this.moConnection.Sent);
        }

        [TestMethod]
        public async Task WebInterfaceIsServed()
        {
            StringAssert.Contains(await this.moClient.GetStringAsync(""), "NOnkyo Web Interface");
            foreach (var lsUrl in new[] { "Web/style.less", "Web/pages/home.html", "Web/js/mainmodule.js", "Web/js/libs/signalr-10.0.11.min.js", "favicon.ico" })
            {
                using var loResponse = await this.moClient.GetAsync(lsUrl);
                Assert.AreEqual(HttpStatusCode.OK, loResponse.StatusCode, lsUrl);
            }
            using var loOutside = await this.moClient.GetAsync("Web/..%2fNLog.config");
            Assert.AreEqual(HttpStatusCode.NotFound, loOutside.StatusCode);
        }

        [TestMethod]
        public async Task ForeignHostIsRejectedOnLocalServer()
        {
            using var loRequest = new HttpRequestMessage(HttpMethod.Get, "api/Power/GetState");
            loRequest.Headers.Host = "example.com";
            using var loResponse = await this.moClient.SendAsync(loRequest);
            Assert.AreEqual(HttpStatusCode.BadRequest, loResponse.StatusCode);
        }

        [TestMethod]
        public async Task BrowserIsNotified()
        {
            await using var loHub = new HubConnectionBuilder().WithUrl(this.moServer.CurrentServerUrl + "commandHub").Build();
            var loVolume = new TaskCompletionSource<int>();
            loHub.On<int>("volumeChanged", value => loVolume.TrySetResult(value));
            await loHub.StartAsync();

            this.moConnection.Receive("!1MVL2A");

            Assert.AreEqual(42, await loVolume.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        }

        [TestMethod]
        public void AlbumImageIsNotProcessedTwice()
        {
            var loImage = CommandBase.GetCommand<NetJacketArt>();
            foreach (var lsMessage in new[] { "!1NJA10FFD8", "!1NJA12FFD9" })
            {
                this.moConnection.Receive(lsMessage);
                loImage.Match(lsMessage);
            }
            CollectionAssert.AreEqual(new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 }, loImage.Album);
        }

        [TestMethod]
        public void UsedPortThrowsAndServerCanRestart()
        {
            int lnPort = this.moClient.BaseAddress.Port;
            var loSecond = new RESTServer();
            Assert.Throws<System.IO.IOException>(() => loSecond.StartServer(true, lnPort));
            Assert.IsFalse(loSecond.IsServerStarted);

            this.moServer.StopServer();
            Assert.IsFalse(this.moServer.IsServerStarted);
            this.moServer.StartServer(true, lnPort);
            Assert.IsTrue(this.moServer.IsServerStarted);
        }
    }
}
