using System.ComponentModel.DataAnnotations;
using Reachout.Models;

namespace Reachout.Tests;

public class VolunteerProfileViewModelTests
{
    // Tester maksimal lengde på frivillig informasjon.
    [Fact]
    public void VolunteerProfile_RejectsInformationOver2000Characters()
    {
        // Arrange
        var model = new VolunteerProfileViewModel
        {
            Area = "Kristiansand",
            Role = "Frivillig",
            Information = new string('x', 2001)
        };

        // Act
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            errors,
            validateAllProperties: true);

        // Assert
        Assert.Contains(errors,
            error => error.MemberNames.Contains(
                nameof(VolunteerProfileViewModel.Information)));
    }
}