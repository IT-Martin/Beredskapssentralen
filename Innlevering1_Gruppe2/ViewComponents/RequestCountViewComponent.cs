using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reachout.DataAccess;

namespace Reachout.ViewComponents;

public class RequestCountViewComponent(ApplicationDbContext context) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return View(0);

        var supplier = UserClaimsPrincipal.IsInRole("Private");
        var count = await context.Reservations.AsNoTracking().CountAsync(reservation =>
            reservation.reservation_status == "Venter på svar" &&
            (supplier ? reservation.ResourceMatch.Resource.account_id == accountId : reservation.public_actor_account_id == accountId));
        return View(count);
    }
}
