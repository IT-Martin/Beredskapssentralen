namespace Reachout.Models;
public static class ResourceTypeIcon
{
    public static string CategoryClass(string? categoryName) => categoryName?.Trim().ToLowerInvariant() switch
    {
        "vann" => "map-category-water",
        "strøm" => "map-category-power",
        "kjøretøy" or "kjoeretoy" or "bil" => "map-category-vehicle",
        "utstyr" or "verktøy" or "verktoy" or "heisekran" or "kran" or "tilhenger" => "map-category-equipment",
        "lokaler" => "map-category-building",
        "frivillige" or "frivillig" => "map-category-volunteer",
        _ => "map-category-other"
    };

    public static string For(string? categoryName, string? resourceName = null)
    {
        var category = categoryName?.Trim().ToLowerInvariant() ?? "";
        var name = resourceName?.Trim().ToLowerInvariant() ?? "";

        if (category is "kjøretøy" or "kjoeretoy" or "bil")
        {
            if (name.Contains("helikopter")) return "fa-solid fa-helicopter";
            if (name.Contains("traktor")) return "fa-solid fa-tractor";
            if (name.Contains("buss")) return "fa-solid fa-bus";
            if (name.Contains("gravemaskin")) return "custom-icon icon-backhoe";
            if (name.Contains("ambulanse")) return "fa-solid fa-truck-medical";
            if (name.Contains("brannbil")) return "custom-icon icon-firetruck";
            if (name.Contains("lastebil")) return "fa-solid fa-truck";
            if (name.Contains("båt") || name.Contains("baat") || name.Contains("skip")) return "fa-solid fa-ship";
            if (name == "bil" || name.Contains("personbil")) return "fa-solid fa-car";
        }

        if (category is "utstyr" or "verktøy" or "verktoy")
        {
            if (name.Contains("drone")) return "custom-icon icon-drone";
            if (name.Contains("førstehjelp") || name.Contains("forstehjelp")) return "fa-solid fa-kit-medical";
        }

        return categoryName?.Trim().ToLowerInvariant() switch
        {
            "kjøretøy" or "kjoeretoy" => "fa-solid fa-truck",
            "bil" => "fa-solid fa-car",
            "heisekran" or "kran" => "custom-icon icon-crane",
            "frivillige" or "frivillig" => "fa-solid fa-people-group",
            "tilhenger" => "fa-solid fa-trailer",
            "lokaler" => "fa-solid fa-building",
            "strøm" => "fa-solid fa-bolt",
            "vann" => "fa-solid fa-droplet",
            "utstyr" or "verktøy" or "verktoy" => "fa-solid fa-toolbox",
            "førstehjelp" or "forstehjelp" => "fa-solid fa-kit-medical",
            _ => "fa-solid fa-location-dot"
        };
    }
}
