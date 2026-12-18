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
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace NOnkyo.ISCP
{
    /// <summary>
    /// Laedt das Albumcover ueber den Link, den der Receiver sendet
    /// </summary>
    public static class AlbumImageLoader
    {
        private static readonly byte[][] ImageSignatures =
        {
            new byte[] { 0xFF, 0xD8, 0xFF },        //JPEG
            new byte[] { 0x89, 0x50, 0x4E, 0x47 },  //PNG
            new byte[] { 0x47, 0x49, 0x46, 0x38 },  //GIF
            new byte[] { 0x42, 0x4D }               //BMP
        };

        //Das Bild liegt immer auf dem Receiver im lokalen Netz: kein Proxy, keine Weiterleitung
        private static readonly HttpClient moHttpClient = new HttpClient(new SocketsHttpHandler()
        {
            UseProxy = false,
            AllowAutoRedirect = false
        })
        {
            Timeout = TimeSpan.FromSeconds(10),
            MaxResponseContentBufferSize = 10 * 1024 * 1024
        };

        /// <returns>Bilddaten oder null, wenn der Receiver kein Bild liefert</returns>
        public static async Task<byte[]> LoadAsync(string psImageUrl, Device poDevice)
        {
            Uri loUri;
            if (!Uri.TryCreate(psImageUrl, UriKind.Absolute, out loUri) || loUri.Host != poDevice.IP.ToString())
                return null;

            var loImage = await moHttpClient.GetByteArrayAsync(loUri).ConfigureAwait(false);
            return ImageSignatures.Any(item => loImage.AsSpan().StartsWith(item)) ? loImage : null;
        }
    }
}
