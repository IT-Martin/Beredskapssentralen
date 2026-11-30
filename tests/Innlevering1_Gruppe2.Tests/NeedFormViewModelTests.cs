using System.ComponentModel.DataAnnotations;
using Reachout.Models;

namespace Reachout.Tests;

public class NeedFormViewModelTests
{
    // Tester gyldige geografiske grenseverdier.
    [Fact]
    public void NeedForm_AcceptsExactCoordinateBoundaries()
    {
        // Arrange
        var model = ValidNeedModel();
        model.Latitude = -90;
        model.Longitude = 180;

        // Act
        var errors = Validate(model);

        // Assert
        Assert.Empty(errors);
    }

    // Tester breddegrad utenfor gyldig område.
    [Fact]
    public void NeedForm_RejectsLatitudeOutsideRange()
    {
        // Arrange
        var model = ValidNeedModel();
        model.Latitude = 90.01;

        // Act
        var errors = Validate(model);

        // Assert
        Assert.Contains(errors,
            error => error.MemberNames.Contains(
                nameof(NeedFormViewModel.Latitude)));
    }

    // Tester lengdegrad utenfor gyldig område.
    [Fact]
    public void NeedForm_RejectsLongitudeOutsideRange()
    {
        // Arrange
        var model = ValidNeedModel();
        model.Longitude = -180.01;

        // Act
        var errors = Validate(model);

        // Assert
        Assert.Contains(errors,
            error => error.MemberNames.Contains(
                nameof(NeedFormViewModel.Longitude)));
    }

    // Oppretter en gyldig modell som kan gjenbrukes.
    private static NeedFormViewModel ValidNeedModel()
    {
        return new NeedFormViewModel
        {
            Title = "Trenger hjelp",
            ResourceTypeId = 1,
            Address = "Kristiansand",
            Latitude = 58.15,
            Longitude = 8.00
        };
    }

    // Returnerer eventuelle valideringsfeil.
    private static IReadOnlyList<ValidationResult> Validate(
        object model)
    {
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            results,
            validateAllProperties: true);

        return results;
    }
}