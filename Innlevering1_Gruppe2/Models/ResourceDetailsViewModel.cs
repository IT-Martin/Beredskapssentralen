using System.ComponentModel.DataAnnotations;
using Reachout.Models.Entities;

namespace Reachout.Models;
public class ResourceDetailsViewModel
{
    public Resource Resource { get; set; } = null!;
    public string CurrentStatus { get; set; } = string.Empty;
    public List<Availability> Periods { get; set; } = new();
    public List<ReservedPeriod> ReservedPeriods { get; set; } = new();
    public List<ResourceNeed> Needs { get; set; } = new();
    public ReservationFormViewModel Request { get; set; } = new();
    public bool CanEdit { get; set; }
    public bool PreferredNeedUnavailable { get; set; }
}

public record ReservedPeriod(DateTime Start, DateTime End);
