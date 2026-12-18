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
    public class CommandController : ControllerBase
    {
        [HttpGet]
        public IActionResult Send([FromQuery, BindRequired] string command)
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendPackage(command);
            return Ok();
        }
    }
}
