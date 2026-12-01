using Reachout.Models.Entities;
using Reachout.Services;

namespace Reachout.Tests;

public class ResourceAvailabilityTests
{
    [Fact]
    public async Task StatusUsesCurrentPeriodsAndOnlyAcceptedReservations()
    {
        await using var context = TestDatabase.CreateContext();
        var future = TestDatabase.CreateResource(context, name: "Senere");
        var free = TestDatabase.CreateResource(context, name: "Ledig");
        var booked = TestDatabase.CreateResource(context, name: "Reservert");
        var now = DateTime.Now;
        context.AvailabilityPeriods.AddRange(
            new Availability { resource_id = future.resource_id, available_from = now.AddHours(1), available_to = now.AddHours(4) },
            new Availability { resource_id = free.resource_id, available_from = now.AddHours(-1), available_to = now.AddHours(4) },
            new Availability { resource_id = booked.resource_id, available_from = now.AddHours(-1), available_to = now.AddHours(4) });
        context.Reservations.AddRange(
            new Reservation { ResourceMatch = new ResourceMatch { resource_id = free.resource_id, public_actor_account_id = 2 }, public_actor_account_id = 2, reservation_status = "Venter på svar", requested_start = now.AddMinutes(-5), requested_end = now.AddHours(1) },
            new Reservation { ResourceMatch = new ResourceMatch { resource_id = booked.resource_id, public_actor_account_id = 2 }, public_actor_account_id = 2, reservation_status = "Godtatt", requested_start = now.AddMinutes(-5), requested_end = now.AddHours(1) });
        await context.SaveChangesAsync();

        var statuses = await ResourceAvailability.GetStatusesAsync(context, new[] { future, free, booked });

        Assert.Equal("Ikke ledig nå", statuses[future.resource_id]);
        Assert.Equal("Ledig nå", statuses[free.resource_id]);
        Assert.Equal("Reservert nå", statuses[booked.resource_id]);
    }

    [Fact]
    public void ArchivedAndUnavailableResourcesAreNotShownAsFree()
    {
        Assert.Equal("Arkivert", ResourceAvailability.Status(new Resource { archived = true }, true, false));
        Assert.Equal("Ikke ledig nå", ResourceAvailability.Status(new Resource { availability_status = "Ikke tilgjengelig" }, true, false));
    }
}
