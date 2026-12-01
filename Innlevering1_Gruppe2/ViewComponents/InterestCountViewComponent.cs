using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reachout.DataAccess;

namespace Reachout.ViewComponents;

public class InterestCountViewComponent(ApplicationDbContext context) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!int.TryParse(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return View(0);

        var supplier = UserClaimsPrincipal.IsInRole("Private");
        var count = await context.VolunteerInterests.AsNoTracking().CountAsync(interest =>
            interest.interest_status == "Venter på svar" &&
            (supplier ? interest.VolunteerProfile.account_id == accountId : interest.ResourceNeed.public_actor_account_id == accountId));
        return View(count);
    }
}
