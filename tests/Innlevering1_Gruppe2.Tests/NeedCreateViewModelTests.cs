using System.ComponentModel.DataAnnotations;
using Innlevering1_Gruppe2.Models;

namespace Reachout.Tests;

public class NeedCreateViewModelTests
{
    // Tester ugyldige felt ved opprettelse av behov.
    [Theory]
    [InlineData("Title", 0)]
    [InlineData("Title", 201)]
    [InlineData("Description", 4001)]
    [InlineData("Region", 0)]
    [InlineData("Region", 201)]
    [InlineData("ResourceTypeId", -1)]
    public void NeedCreate_RejectsInvalidFields(
        string property,
        int value)
    {
        // Arrange
        var model = new NeedCreateViewModel
        {
            Title = "Trenger strøm",
            Description = "Aggregat ønskes",
            ResourceTypeId = 1,
            Region = "Kristiansand"
        };

        if (property == "ResourceTypeId")
        {
            // Tester manglende ressurskategori.
            model.ResourceTypeId = null;
        }
        else
        {
            typeof(NeedCreateViewModel)
                .GetProperty(property)!
                .SetValue(model, new string('x', value));
        }

        // Act
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            errors,
            validateAllProperties: true);

        // Assert
        Assert.Contains(errors,
            error => error.MemberNames.Contains(property));
    }
}