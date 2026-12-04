using Microsoft.AspNetCore.Mvc;
using Microsoft.FeatureManagement;
using Microsoft.FeatureManagement.Mvc;

namespace Silinecek.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserAgentController : ControllerBase
    {
        [HttpGet]
        [FeatureGate("NewFeature")] // FeatureGate ve özelliğin adı ("NewFeature") yazılmalı
        public IActionResult CheckBrowser()
        {
            return Ok("Tarayıcı kontrolü başarılı.");
        }
    }
}
