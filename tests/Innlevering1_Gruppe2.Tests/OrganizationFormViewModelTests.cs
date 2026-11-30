using System.ComponentModel.DataAnnotations;
using Reachout.Models;

namespace Reachout.Tests;

public class OrganizationFormViewModelTests
{
    [Theory]
    [InlineData("123 456 785", true)]
    [InlineData("123456785", true)]
    [InlineData("123456784", false)]
    [InlineData("12345678", false)]
    [InlineData("000000000", false)]
    public void ValidatesOrganizationNumber(string number, bool expected)
    {
        var model = new OrganizationFormViewModel
        {
            Name = "Eksempelkommune",
            Type = "Kommune",
            Number = number,
            Email = "kontakt@example.test",
            Contact = "Kontaktperson"
        };

        var valid = Validator.TryValidateObject(model, new ValidationContext(model), null, true);

        Assert.Equal(expected, valid);
    }
    // Tester at mellomrom fjernes fra organisasjonsnummeret.
    [Theory]
    [InlineData("123456785", "123456785")]
    [InlineData("123 456 785", "123456785")]
    [InlineData(" 123 456 785 ", "123456785")]
    [InlineData("123\t456\n785", "123456785")]
    [InlineData("123-456-785", "123-456-785")]
    [InlineData("", "")]
    public void OrganizationNumber_RemovesOnlyWhitespace(
        string input,
        string expected)
    {
        // Arrange
        var model = new OrganizationFormViewModel
        {
            Number = input
        };

        // Act
        var result = model.NormalizedNumber;

        // Assert
        Assert.Equal(expected, result);
    }
}
