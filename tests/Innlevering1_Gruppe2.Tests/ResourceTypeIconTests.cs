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
}
