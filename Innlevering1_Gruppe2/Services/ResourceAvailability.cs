using Microsoft.EntityFrameworkCore;
using Reachout.DataAccess;
using Reachout.Models.Entities;

namespace Reachout.Services;

public static class ResourceAvailability
{
    public static string Status(Resource resource, bool available, bool reserved)
    {
        if (resource.archived) return "Arkivert";
        if (reserved) return "Reservert nå";
        return resource.availability_status != "Ikke tilgjengelig" && available ? "Ledig nå" : "Ikke ledig nå";
    }

    public static async Task<Dictionary<int, string>> GetStatusesAsync(ApplicationDbContext context, IEnumerable<Resource> resources)
    {
        var items = resources.ToList();
        var ids = items.Select(resource => resource.resource_id).ToList();
        if (ids.Count == 0) return new Dictionary<int, string>();
        var now = DateTime.Now;
        var available = (await context.AvailabilityPeriods.AsNoTracking()
            .Where(period => period.resource_id.HasValue && ids.Contains(period.resource_id.Value) && period.available_from <= now && period.available_to > now)
            .Select(period => period.resource_id!.Value).Distinct().ToListAsync()).ToHashSet();
        var reserved = (await context.Reservations.AsNoTracking()
            .Where(reservation => ids.Contains(reservation.ResourceMatch.resource_id) && reservation.reservation_status == "Godtatt" && reservation.requested_start <= now && reservation.requested_end > now)
            .Select(reservation => reservation.ResourceMatch.resource_id).Distinct().ToListAsync()).ToHashSet();
        return items.ToDictionary(resource => resource.resource_id,
            resource => Status(resource, available.Contains(resource.resource_id), reserved.Contains(resource.resource_id)));
    }
}
