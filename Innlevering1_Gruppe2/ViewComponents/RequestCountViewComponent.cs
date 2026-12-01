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

        if (UserClaimsPrincipal.IsInRole("Private"))
        {
            ViewData["CountDescription"] = "forespørsler venter på svar fra deg";
            var pending = await context.Reservations.AsNoTracking().CountAsync(reservation =>
                reservation.reservation_status == "Venter på svar" &&
                reservation.ResourceMatch.Resource.account_id == accountId);
            return View(pending);
        }

        if (UserClaimsPrincipal.IsInRole("Public"))
        {
            ViewData["CountDescription"] = "forespørsler er godkjent eller avslått, inkludert tidligere svar";
            var answered = await context.Reservations.AsNoTracking().CountAsync(reservation =>
                reservation.public_actor_account_id == accountId &&
                (reservation.reservation_status == "Godtatt" || reservation.reservation_status == "Avslått"));
            return View(answered);
        }

        return View(0);
    }
}
