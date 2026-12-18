using NOnkyo.ISCP;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NOnkyo.Web.Controller
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class AudioMutingController : ControllerBase
    {
        [HttpGet]
        public bool GetState()
        {
            return ISCP.Command.CommandBase.GetCommand<ISCP.Command.AudioMuting>().Mute;
        }

        [HttpGet]
        public IActionResult MuteOn()
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.AudioMuting.Chose(true, loConnection.CurrentDevice));
            return Ok();
        }

        [HttpGet]
        public IActionResult MuteOff()
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.AudioMuting.Chose(false, loConnection.CurrentDevice));
            return Ok();
        }
    }
}