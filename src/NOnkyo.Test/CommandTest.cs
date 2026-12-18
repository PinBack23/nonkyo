#region License
/*Copyright (c) 2013, Karl Sparwald
All rights reserved.

Redistribution and use in source and binary forms, with or without modification, are permitted provided that 
the following conditions are met:

* Redistributions of source code must retain the above copyright notice, this list of conditions and the following 
disclaimer.

* Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the 
following disclaimer in the documentation and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS
OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF 
MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE 
COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, 
EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF 
SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER 
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING 
NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED 
OF THE POSSIBILITY OF SUCH DAMAGE.*/
#endregion

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NOnkyo.ISCP;
using NOnkyo.ISCP.Command;

namespace NOnkyo.Test
{
    [TestClass]
    public class CommandTest
    {
        [TestMethod]
        public void NetJacketArtTest()
        {
            NetJacketArt loCommand = CommandBase.CommandList.First(item => item is NetJacketArt) as NetJacketArt;
            bool lbLastMatch = false;

            foreach (string lsLine in Properties.Resources.NetJacketArt.Split())
            {
                lbLastMatch = loCommand.Match(lsLine);
            }
            Assert.AreEqual(true, lbLastMatch);
            Assert.AreEqual(true, loCommand.IsReady);
            Assert.IsNotNull(loCommand.Album);
        }

        [TestMethod]
        public void NetJacketArtLinkTest()
        {
            var loCommand = CommandBase.GetCommand<NetJacketArt>();

            Assert.IsTrue(loCommand.Match("!1NJA2-http://192.168.178.28/album_art.cgi\u001a\r\n"));
            Assert.AreEqual("http://192.168.178.28/album_art.cgi", loCommand.ImageUrl);
            Assert.IsFalse(loCommand.IsReady);

            Assert.IsTrue(loCommand.Match("!1NJAn-\u001a\r\n"));
            Assert.IsNull(loCommand.ImageUrl);
            Assert.IsNull(loCommand.Album);
        }

        [TestMethod]
        public async System.Threading.Tasks.Task AlbumImageLoaderTest()
        {
            var loImage = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3 };
            var loDevice = new Device() { IP = System.Net.IPAddress.Loopback };

            CollectionAssert.AreEqual(loImage, await LoadImage(loImage, loDevice, "127.0.0.1"));
            Assert.IsNull(await LoadImage(new byte[0], loDevice, "127.0.0.1"), "Leeres Bild");
            Assert.IsNull(await LoadImage(new byte[] { 1, 2, 3, 4 }, loDevice, "127.0.0.1"), "Kein Bild");
            Assert.IsNull(await AlbumImageLoader.LoadAsync("http://example.com/a.jpg", loDevice), "Fremder Server");
        }

        /// <summary>
        /// Antwortet wie der TX-Receiver: HTTP/1.0 mit "Content-size" statt "Content-Length"
        /// </summary>
        private static async System.Threading.Tasks.Task<byte[]> LoadImage(byte[] poBody, Device poDevice, string psHost)
        {
            var loListener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            loListener.Start();
            try
            {
                int lnPort = ((System.Net.IPEndPoint)loListener.LocalEndpoint).Port;
                var loLoad = AlbumImageLoader.LoadAsync("http://{0}:{1}/album_art.cgi".FormatWith(psHost, lnPort), poDevice);
                using (var loClient = await loListener.AcceptTcpClientAsync())
                {
                    var loStream = loClient.GetStream();
                    await loStream.ReadAtLeastAsync(new byte[4096], 1);
                    await loStream.WriteAsync(System.Text.Encoding.ASCII.GetBytes("HTTP/1.0 200 OK\r\nContent-size: {0}\r\nContent-type: image/jpeg\r\n\r\n".FormatWith(poBody.Length)));
                    await loStream.WriteAsync(poBody);
                }
                return await loLoad;
            }
            finally
            {
                loListener.Stop();
            }
        }
    }
}
