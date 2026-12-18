using Microsoft.AspNetCore.SignalR;

namespace NOnkyo.Web.Hubs
{
    /// <summary>
    /// Meldet Zustandsaenderungen des Receivers an die Browser (siehe RESTServer.Connection_MessageReceived).
    /// </summary>
    public class CommandHub : Hub
    {
    }
}
