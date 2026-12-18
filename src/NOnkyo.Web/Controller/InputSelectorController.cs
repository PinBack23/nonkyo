using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NOnkyo.ISCP;
using NOnkyo.ISCP.Models;

namespace NOnkyo.Web.Controller
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class InputSelectorController : ControllerBase
    {
        [HttpGet]
        public string GetState()
        {
            return ISCP.Command.CommandBase.GetCommand<ISCP.Command.InputSelector>().CurrentInputSelector.ToString();
        }

        [HttpGet]
        public EInputSelector GetEnumState()
        {
            return ISCP.Command.CommandBase.GetCommand<ISCP.Command.InputSelector>().CurrentInputSelector;
        }

        [HttpGet]
        public string GetDescriptionState()
        {
            return ISCP.Command.CommandBase.GetCommand<ISCP.Command.InputSelector>().CurrentInputSelector.ToDescription();
        }

        [HttpGet]
        public List<InputSelectorItem> AllSelectors()
        {
            return InputSelectorItem.AllItems;
        }

        [HttpGet]
        public IActionResult Set([FromQuery, BindRequired] string selector)
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            EInputSelector leInputSelector = selector.ToEnum<EInputSelector>();
            loConnection.SendCommand(ISCP.Command.InputSelector.Chose(leInputSelector, loConnection.CurrentDevice));
            return Ok();
        }

        [HttpGet]
        public IActionResult SetEnum([FromQuery, BindRequired] EInputSelector selector)
        {
            var loConnection = ContainerAccessor.Container.Resolve<IConnection>();
            loConnection.SendCommand(ISCP.Command.InputSelector.Chose(selector, loConnection.CurrentDevice));
            return Ok();
        }

    }
}
