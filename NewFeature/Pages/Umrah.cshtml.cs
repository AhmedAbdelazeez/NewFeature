using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace NewFeature.Pages
{
    // The Umrah landing page and its two upload pages (pilgrims, vouchers). Restricted to the Umrah
    // department role (plus Admin/CEO/Administrator, who can see every department).
    [Authorize(Roles = "Admin,CEO,Administrator,UMRAH")]
    public class UmrahModel : PageModel
    {
        public void OnGet()
        {
        }
    }

    [Authorize(Roles = "Admin,CEO,Administrator,UMRAH")]
    public class UmrahPilgrimsModel : PageModel
    {
        public void OnGet()
        {
        }
    }

    [Authorize(Roles = "Admin,CEO,Administrator,UMRAH")]
    public class UmrahVouchersModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
