
using FixTrack.Data.Seed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixTrack.Controllers
{
    [Authorize(Roles = FixTrackRoles.Resident)]
    public class ResidentController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
