using Reachout.Controllers;
using Reachout.Models;
using Reachout.Models.Entities;
using Reachout.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Reachout.Tests;

public class LoginControllerTests
/*
 Tester for å sikre at LoginController fungerer som forventet, inkludert
 håndtering av innlogging med ukjent e-post eller feil passord,
 samt riktig feilmelding i begge tilfeller.
 */
{
    [Fact]
    public async Task Login_Post_RejectsUnknownEmail()
    /* Test for å sikre at innlogging med en ukjent e-postadresse gir riktig feilmelding. */
    {
        await using var context = TestDatabase.CreateContext();
        var controller = new LoginController(context, CreateAccountService(context));

        var result = await controller.Index(new LoginViewModel
        {
            Email = "missing@example.com",
            Password = "password123"
        });

        Assert.IsType<ViewResult>(result);
        Assert.Contains(controller.ModelState[string.Empty]!.Errors,
            error => error.ErrorMessage == "Kunne ikke logge inn. Kontroller e-post og passord, eller prøv igjen om noen minutter.");
    }

    [Fact]
    public async Task Login_Post_RejectsIncorrectPassword()
    /* Test for å sikre at innlogging med en korrekt e-postadresse, men feil passord,
       gir riktig feilmelding.*/
    {
        await using var context = TestDatabase.CreateContext();
        var account = await context.Accounts.FindAsync(1);
        Assert.NotNull(account);
        account.password_hash = new PasswordHasher<Account>()
            .HashPassword(account, "correct-password");
        await context.SaveChangesAsync();

        var controller = new LoginController(context, CreateAccountService(context));

        var result = await controller.Index(new LoginViewModel
        {
            Email = " OWNER@example.com ",
            Password = "wrong-password"
        });

        Assert.IsType<ViewResult>(result);
        Assert.Contains(controller.ModelState[string.Empty]!.Errors,
            error => error.ErrorMessage == "Feil e-post eller passord.");
    }

    private static AccountService CreateAccountService(Reachout.DataAccess.ApplicationDbContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["LocalPreview"] = "true" })
            .Build();
        return new AccountService(context, configuration);
    }
    // Kontrollerer at fem mislykkede forsøk låser kontoen.
[Fact]
public async Task Login_Post_LocksAccountAfterFiveFailedAttempts()
{
    // Arrange
    await using var context = TestDatabase.CreateContext();
    var account = await context.Accounts.FindAsync(1);

    account!.password_hash = new PasswordHasher<Account>()
        .HashPassword(account, "correct-password");

    account.failed_attempts = 4;
    await context.SaveChangesAsync();

    var controller = new LoginController(
        context, CreateAccountService(context));

    var before = DateTime.UtcNow;

    // Act
    var result = await controller.Index(new LoginViewModel
    {
        Email = account.email,
        Password = "wrong-password"
    });

    // Assert
    Assert.IsType<ViewResult>(result);
    Assert.NotNull(account.locked_until);
    Assert.True(account.locked_until > before);
    Assert.Equal(0, account.failed_attempts);
}

// Kontrollerer at en låst konto ikke kan logge inn.
[Fact]
public async Task Login_Post_RejectsLockedAccount()
{
    // Arrange
    await using var context = TestDatabase.CreateContext();
    var account = await context.Accounts.FindAsync(1);

    account!.password_hash = new PasswordHasher<Account>()
        .HashPassword(account, "correct-password");

    account.locked_until = DateTime.UtcNow.AddMinutes(5);
    await context.SaveChangesAsync();

    var controller = new LoginController(
        context, CreateAccountService(context));

    // Act
    var result = await controller.Index(new LoginViewModel
    {
        Email = account.email,
        Password = "correct-password"
    });

    // Assert
    Assert.IsType<ViewResult>(result);
    Assert.False(controller.ModelState.IsValid);
}

// Kontrollerer at ugyldig ModelState stopper innlogging.
[Fact]
public async Task Login_Post_RejectsInvalidModelState()
{
    // Arrange
    await using var context = TestDatabase.CreateContext();

    var controller = new LoginController(
        context, CreateAccountService(context));

    var model = new LoginViewModel();

    controller.ModelState.AddModelError(
        nameof(model.Email), "Ugyldig e-post.");

    // Act
    var result = await controller.Index(model);

    // Assert
    var view = Assert.IsType<ViewResult>(result);
    Assert.Same(model, view.Model);
    Assert.False(controller.ModelState.IsValid);
}

// Kontrollerer at sperret konto avvises,
// selv når passordet er riktig.
[Fact]
public async Task Login_Post_RejectsRevokedAccount()
{
    // Arrange
    await using var context = TestDatabase.CreateContext();
    var account = await context.Accounts.FindAsync(1);

    account!.password_hash = new PasswordHasher<Account>()
        .HashPassword(account, "correct-password");

    account.access_revoked = true;
    await context.SaveChangesAsync();

    var controller = new LoginController(
        context, CreateAccountService(context));

    // Act
    var result = await controller.Index(new LoginViewModel
    {
        Email = account.email,
        Password = "correct-password"
    });

    // Assert
    Assert.IsType<ViewResult>(result);
    Assert.False(controller.ModelState.IsValid);
    }
// Kontrollerer at anonyme brukere får innloggingssiden.
[Fact]
public void Login_Get_ReturnsLoginViewForAnonymousUser()
{
    // Arrange
    using var context = TestDatabase.CreateContext();

    var controller = new LoginController(
        context, CreateAccountService(context));

    controller.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity())
        }
    };

    // Act
    var result = controller.Index();

    // Assert
    var view = Assert.IsType<ViewResult>(result);
    Assert.IsType<LoginViewModel>(view.Model);
}

// Kontrollerer at en allerede innlogget bruker
// sendes videre til forsiden.
[Fact]
public void Login_Get_RedirectsAuthenticatedUser()
{
    // Arrange
    using var context = TestDatabase.CreateContext();

    var controller = new LoginController(
        context, CreateAccountService(context));

    controller.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.Name, "Testbruker") },
                    "TestAuthentication"))
        }
    };

    // Act
    var result = controller.Index();

    // Assert
    var redirect = Assert.IsType<RedirectToActionResult>(result);

    Assert.Equal("Home", redirect.ControllerName);
    Assert.Equal("Index", redirect.ActionName);
    }
// Kontrollerer at ugyldig registrering ikke oppretter konto.
[Fact]
public async Task Register_Post_RejectsInvalidModelState()
{
    // Arrange
    await using var context = TestDatabase.CreateContext();
    var countBefore = await context.Accounts.CountAsync();

    var controller = new LoginController(
        context, CreateAccountService(context));

    var model = new AccountRegistrationViewModel();

    controller.ModelState.AddModelError(
        nameof(model.Email), "Ugyldig e-post.");

    // Act
    var result = await controller.Register(model);

    // Assert
    Assert.IsType<ViewResult>(result);
    Assert.Equal(countBefore, await context.Accounts.CountAsync());
}

// Kontrollerer at samme e-post ikke kan registreres to ganger.
[Fact]
public async Task Register_Post_RejectsDuplicateEmail()
{
    // Arrange
    await using var context = TestDatabase.CreateContext();
    var countBefore = await context.Accounts.CountAsync();

    var controller = new LoginController(
        context, CreateAccountService(context));

    var model = new AccountRegistrationViewModel
    {
        Email = " OWNER@EXAMPLE.COM ",
        ContactName = "Testbruker",
        Phone = "12345678",
        Password = "password123",
        ConfirmPassword = "password123"
    };

    // Act
    var result = await controller.Register(model);

    // Assert
    Assert.IsType<ViewResult>(result);
    Assert.False(controller.ModelState.IsValid);
    Assert.True(controller.ModelState.ContainsKey(nameof(model.Email)));
    Assert.Equal(countBefore, await context.Accounts.CountAsync());
    }
// Tester hvordan registreringssiden håndterer invitasjoner.
[Theory]
[InlineData(false, false, false, true)]
[InlineData(true, false, false, false)]
[InlineData(false, true, false, false)]
[InlineData(false, false, true, false)]
public async Task Register_Get_OnlyUsesValidInvitations(
    bool expired,
    bool used,
    bool revoked,
    bool expectedValid)
{
    // Arrange
    await using var context = TestDatabase.CreateContext();

    const string token = "test-invitation";

    var organization = new PublicOrganization
    {
        organization_name = "Testkommune",
        organization_number = "123456785",
        approval_status = "Godkjent"
    };

    var invitation = new OrganizationInvitation
    {
        PublicOrganization = organization,
        email = "public@example.com",
        token_hash = AccountService.Hash(token),
        expires_at = DateTime.UtcNow.AddDays(expired ? -1 : 1),
        used_at = used ? DateTime.UtcNow : null,
        revoked = revoked
    };

    context.OrganizationInvitations.Add(invitation);
    await context.SaveChangesAsync();

    var controller = new LoginController(
        context, CreateAccountService(context));

    // Act
    var result = await controller.Register(invitation: token);

    // Assert
    var view = Assert.IsType<ViewResult>(result);

    var model = Assert.IsType<AccountRegistrationViewModel>(
        view.Model);

    Assert.Equal(
        expectedValid ? invitation.email : string.Empty,
        model.Email);
}
}
