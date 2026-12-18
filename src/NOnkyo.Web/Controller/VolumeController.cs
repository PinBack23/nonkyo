using NOnkyo.ISCP;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NOnkyo.Web.Controller
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class VolumeController : ControllerBase
    {

        [HttpGet]
        public int GetMaxVolume()
        {
            return ContainerAccessor.Container.Resolve<IConnection>().CurrentDevice.MaxVolume;
        }

        [HttpGet]
        public int GetVolume()
        {
            return ISCP.Command.CommandBase.GetCommand<ISCP.Command.MasterVolume>().VolumeLevel;
        }

        [HttpGet]
        public IActionResult SetVolumeUp()
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.MasterVolume.UpCommand());
            return Ok();
        }

        [HttpGet]
        public IActionResult SetVolumeDown()
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.MasterVolume.DownCommand());
            return Ok();
        }

        [HttpGet]
        public IActionResult SetVolume([FromQuery, BindRequired] int volume)
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.MasterVolume.SetLevel(volume, loConnection.CurrentDevice));
            return Ok();
        }

    }
}
