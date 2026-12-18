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
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;
using NOnkyo.ISCP;
using NOnkyo.Web.Hubs;

namespace NOnkyo.Web
{
    public class RESTServer : IRESTServer
    {
        #region Event ServerStateChanged

        public event EventHandler ServerStateChanged;

        protected virtual void OnServerStateChanged()
        {
            this.ServerStateChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region Attributes

        private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private WebApplication moWebApplication;
        private IHubContext<CommandHub> moCommandHub;

        #endregion

        #region Public Methods / Properties

        public string CurrentServerUrl { get; private set; } = string.Empty;

        public bool IsServerStarted
        {
            get { return this.moWebApplication != null; }
        }

        /// <summary>
        /// Startet den Server. Wirft eine Exception, wenn das nicht moeglich ist (z.B. Port belegt).
        /// </summary>
        public void StartServer(bool pbStartOnlyLocal, int pnPort)
        {
            if (this.IsServerStarted)
                return;

            var loWebApplication = CreateWebApplication(pbStartOnlyLocal, pnPort);
            try
            {
                //Task.Run: der Aufruf kommt aus dem UI-Thread und darf dessen SynchronizationContext nicht blockieren
                Task.Run(() => loWebApplication.StartAsync()).GetAwaiter().GetResult();
            }
            catch
            {
                Task.Run(() => loWebApplication.DisposeAsync().AsTask()).GetAwaiter().GetResult();
                throw;
            }

            this.moWebApplication = loWebApplication;
            this.moCommandHub = loWebApplication.Services.GetRequiredService<IHubContext<CommandHub>>();
            this.CurrentServerUrl = "http://{0}:{1}/".FormatWith(pbStartOnlyLocal ? "localhost" : Dns.GetHostName(), pnPort);
            this.BindConnectionEvent();
            this.OnServerStateChanged();
        }

        public void StopServer()
        {
            if (!this.IsServerStarted)
                return;

            var loWebApplication = this.moWebApplication;
            this.UnBindConnectionEvent();
            this.moWebApplication = null;
            this.moCommandHub = null;
            this.CurrentServerUrl = string.Empty;

            try
            {
                Task.Run(async () =>
                {
                    await loWebApplication.StopAsync();
                    await loWebApplication.DisposeAsync();
                }).GetAwaiter().GetResult();
            }
            catch (Exception exp)
            {
                Logger.Error(exp, "Stop REST-Server");
            }
            this.OnServerStateChanged();
        }

        #endregion

        #region Private Methods / Properties

        private static WebApplication CreateWebApplication(bool pbStartOnlyLocal, int pnPort)
        {
            string lsBaseDirectory = AppContext.BaseDirectory;
            var loBuilder = WebApplication.CreateBuilder(new WebApplicationOptions()
            {
                //Ueber den Namen findet MVC die Controller dieser Assembly
                ApplicationName = typeof(RESTServer).Assembly.GetName().Name,
                ContentRootPath = lsBaseDirectory,
                EnvironmentName = Environments.Production
            });

            loBuilder.Logging.ClearProviders();
            loBuilder.Logging.SetMinimumLevel(LogLevel.Warning);
            loBuilder.Logging.AddNLog();

            loBuilder.WebHost.ConfigureKestrel(options =>
            {
                if (pbStartOnlyLocal)
                    options.ListenLocalhost(pnPort);
                else
                    options.ListenAnyIP(pnPort);
            });
            //Offene Browser-Verbindungen sollen das Beenden nicht aufhalten
            loBuilder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(2));

            if (pbStartOnlyLocal)
                loBuilder.Services.AddHostFiltering(options => options.AllowedHosts = new[] { "localhost", "127.0.0.1", "[::1]" });

            loBuilder.Services.AddSignalR();
            loBuilder.Services.AddControllers(options =>
                {
                    //Auch einfache Strings als JSON ausgeben, das erwartet das Web-Interface
                    options.OutputFormatters.RemoveType<StringOutputFormatter>();
                })
                .AddJsonOptions(options =>
                {
                    //Property-Namen unveraendert lassen (DisplayName, Value)
                    options.JsonSerializerOptions.PropertyNamingPolicy = null;
                });

            var loApp = loBuilder.Build();

            if (pbStartOnlyLocal)
                loApp.UseHostFiltering();

            var loContentTypes = new FileExtensionContentTypeProvider();
            loContentTypes.Mappings[".less"] = "text/css";
            string lsWebDirectory = Path.Combine(lsBaseDirectory, "Web");
            loApp.UseStaticFiles(new StaticFileOptions()
            {
                RequestPath = "/Web",
                FileProvider = new PhysicalFileProvider(lsWebDirectory),
                ContentTypeProvider = loContentTypes,
                //Nach einem Update sofort die neuen Dateien verwenden
                OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
            });

            loApp.MapControllers();
            loApp.MapHub<CommandHub>("/commandHub");
            loApp.MapGet("/", () => Results.File(Path.Combine(lsBaseDirectory, "index.html"), "text/html; charset=utf-8"));
            loApp.MapGet("/favicon.ico", () => Results.File(Path.Combine(lsWebDirectory, "favicon.ico"), "image/x-icon"));

            return loApp;
        }

        private void BindConnectionEvent()
        {
            this.UnBindConnectionEvent();
            ContainerAccessor.Container.Resolve<IConnection>().MessageReceived += Connection_MessageReceived;
        }

        private void UnBindConnectionEvent()
        {
            ContainerAccessor.Container.Resolve<IConnection>().MessageReceived -= Connection_MessageReceived;
        }

        #endregion

        #region EventHandler

        private async void Connection_MessageReceived(object sender, MessageReceivedEventArgs e)
        {
            try
            {
                var loCommandHub = this.moCommandHub;
                if (loCommandHub == null)
                    return;

                //Nur die benoetigten Commands auswerten: Match veraendert deren Zustand, und die
                //Oberflaeche wertet dieselben Objekte aus (NetJacketArt wuerde Bilddaten doppelt anhaengen).
                var loPower = ISCP.Command.CommandBase.GetCommand<ISCP.Command.Power>();
                var loVolume = ISCP.Command.CommandBase.GetCommand<ISCP.Command.MasterVolume>();
                var loInputSelector = ISCP.Command.CommandBase.GetCommand<ISCP.Command.InputSelector>();
                var loMuting = ISCP.Command.CommandBase.GetCommand<ISCP.Command.AudioMuting>();

                if (loPower.Match(e.Message))
                    await loCommandHub.Clients.All.SendAsync("powerStateChanged", loPower.IsOn);
                else if (loVolume.Match(e.Message))
                    await loCommandHub.Clients.All.SendAsync("volumeChanged", loVolume.VolumeLevel);
                else if (loInputSelector.Match(e.Message))
                    await loCommandHub.Clients.All.SendAsync("inputSelectorChanged", (int)loInputSelector.CurrentInputSelector);
                else if (loMuting.Match(e.Message))
                    await loCommandHub.Clients.All.SendAsync("muteStateChanged", loMuting.Mute);
            }
            catch (Exception exp)
            {
                Logger.Error(exp, "Notify browser");
            }
        }

        #endregion

    }
}
