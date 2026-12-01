using Reachout.Models;

namespace Reachout.Tests;

/* Testklasse for testing av ResourceTypeIcon. Tester ulike ressurskategorier og deres tilhørende ikoner */
public class ResourceTypeIconTests
{
    [Theory]
    [InlineData("Kjøretøy", "fa-solid fa-truck")]
    [InlineData("Kjoeretoy", "fa-solid fa-truck")]
    [InlineData("Heisekran", "custom-icon icon-crane")]
    [InlineData("Frivillige", "fa-solid fa-people-group")]
    [InlineData("Tilhenger", "fa-solid fa-trailer")]
    [InlineData("Verktøy", "fa-solid fa-toolbox")]
    [InlineData("Førstehjelp", "fa-solid fa-kit-medical")]
    [InlineData("Ukjent", "fa-solid fa-location-dot")]
    public void For_ReturnsIconForResourceCategory(string category, string expectedIcon)
    {
        Assert.Equal(expectedIcon, ResourceTypeIcon.For(category));
    }

    [Theory]
    [InlineData("Kjøretøy", "Traktor", "fa-solid fa-tractor")]
    [InlineData("Utstyr", "Drone", "custom-icon icon-drone")]
    [InlineData("Verktøy", "Drone til søk", "custom-icon icon-drone")]
    [InlineData("Kjøretøy", "Helikopter", "fa-solid fa-helicopter")]
    [InlineData("Kjøretøy", "Buss", "fa-solid fa-bus")]
    [InlineData("Kjøretøy", "Båt", "fa-solid fa-ship")]
    [InlineData("Kjøretøy", "Brannbil", "custom-icon icon-firetruck")]
    [InlineData("Kjøretøy", "Ukjent kjøretøy", "fa-solid fa-truck")]
    [InlineData("Kjøretøy", "Gravemaskin", "custom-icon icon-backhoe")]
    [InlineData("Kjøretøy", "Ambulanse", "fa-solid fa-truck-medical")]
    [InlineData("Kjøretøy", "Lastebil", "fa-solid fa-truck")]
    [InlineData("Kjøretøy", "Bil", "fa-solid fa-car")]
    [InlineData("Kjøretøy", "Personbil", "fa-solid fa-car")]
    [InlineData("Utstyr", "Førstehjelpsutstyr", "fa-solid fa-kit-medical")]
    [InlineData("Ukjent", "Drone", "fa-solid fa-location-dot")]
    [InlineData(null, "Drone til søk", "fa-solid fa-location-dot")]
    public void For_UsesSpecificIconWithinMatchingCategory(
        string? category,
        string resourceName,
        string expectedIcon)
    {
        Assert.Equal(expectedIcon, ResourceTypeIcon.For(category, resourceName));
    }

    [Fact]
    public void For_IsCaseInsensitiveAndTrimsWhitespace()
    {
        Assert.Equal("fa-solid fa-tractor", ResourceTypeIcon.For(" KJØRETØY ", " TRaktor "));
    }
    
    // Tester CSS-klasser for ulike kartkategorier.
    [Theory]
    [InlineData(null, "map-category-other")]
    [InlineData("", "map-category-other")]
    [InlineData("  ", "map-category-other")]
    [InlineData("Vann", "map-category-water")]
    [InlineData("STRØM", "map-category-power")]
    [InlineData(" Kjøretøy ", "map-category-vehicle")]
    [InlineData("Kjoeretoy", "map-category-vehicle")]
    [InlineData("Bil", "map-category-vehicle")]
    [InlineData("Utstyr", "map-category-equipment")]
    [InlineData("Verktoy", "map-category-equipment")]
    [InlineData("Kran", "map-category-equipment")]
    [InlineData("Lokaler", "map-category-building")]
    [InlineData("Frivillig", "map-category-volunteer")]
    [InlineData("Ukjent kategori", "map-category-other")]
    public void CategoryClass_ReturnsCorrectCssClass(
        string? category,
        string expected)
    {
        // Act
        var result = ResourceTypeIcon.CategoryClass(category);

        // Assert
        Assert.Equal(expected, result);
    }

// Tester flere kombinasjoner av kategori og ressursnavn.
    [Theory]
    [InlineData("Bil", "Stor traktor", "fa-solid fa-tractor")]
    [InlineData(" Kjoeretoy ", "TRAKTOR", "fa-solid fa-tractor")]
    [InlineData("Kjøretøy", "Minidrone", "fa-solid fa-truck")]
    [InlineData("Utstyr", "Redningsdrone", "custom-icon icon-drone")]
    [InlineData("Verktoy", "DRONE", "custom-icon icon-drone")]
    [InlineData("Vann", "Drone", "fa-solid fa-droplet")]
    [InlineData("Bil", "Drone", "fa-solid fa-car")]
    [InlineData("Kran", null, "custom-icon icon-crane")]
    [InlineData("Lokaler", "Traktor", "fa-solid fa-building")]
    [InlineData(null, null, "fa-solid fa-location-dot")]
    public void For_HandlesAdditionalNamesAndCategories(
        string? category,
        string? name,
        string expected)
    {
        // Act
        var result = ResourceTypeIcon.For(category, name);

        // Assert
        Assert.Equal(expected, result);
    }
}

