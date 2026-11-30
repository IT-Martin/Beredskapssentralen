using System.ComponentModel.DataAnnotations;
using Reachout.Models;

namespace Reachout.Tests;

public class ReservationFormViewModelTests
{
    // Tester at en reservasjon må ha en gyldig behovs-ID.
    [Fact]
    public void ReservationForm_RejectsZeroNeedId()
    {
        // Arrange
        var model = new ReservationFormViewModel
        {
            NeedId = 0,
            Start = new DateTime(2027, 1, 1, 12, 0, 0),
            End = new DateTime(2027, 1, 1, 13, 0, 0)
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
                nameof(ReservationFormViewModel.NeedId)));
    }
}