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
    public class PowerController : ControllerBase
    {
        [HttpGet]
        public string GetState()
        {
            if (ISCP.Command.CommandBase.GetCommand<ISCP.Command.Power>().IsOn)
                return "ON";
            return "OFF";
        }

        [HttpGet]
        public IActionResult PowerOn()
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.Power.On(loConnection.CurrentDevice));
            return Ok();
        }

        [HttpGet]
        public IActionResult PowerOff()
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.Power.Off(loConnection.CurrentDevice));
            return Ok();
        }
    }
}
