using Reachout.DataAccess;
using Reachout.Models.Entities;
using Reachout.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Reachout.Tests;

public class AccountServiceTests
{
    // Test 1–2:
    // Kontrollerer tilgang for aktive private kontoer
    // og plattformkontoer.
    [Theory]
    [InlineData("Private")]
    [InlineData("Platform")]
    public async Task EligibleAsync_AllowsActiveAccount(string role)
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();
        var service = CreateService(context);

        var account = new Account
        {
            account_type = role,
            access_revoked = false
        };

        // Act
        var result = await service.EligibleAsync(account);

        // Assert
        Assert.True(result);
    }

    // Test 3:
    // Sperrede kontoer skal ikke ha tilgang.
    [Fact]
    public async Task EligibleAsync_RejectsRevokedAccount()
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();
        var service = CreateService(context);

        var account = new Account
        {
            account_type = "Private",
            access_revoked = true
        };

        // Act
        var result = await service.EligibleAsync(account);

        // Assert
        Assert.False(result);
    }

    // Test 4–6:
    // Offentlige aktører må ha bekreftet e-post
    // og tilhøre en godkjent organisasjon.
    [Theory]
    [InlineData(false, "Godkjent", false)]
    [InlineData(true, "Venter", false)]
    [InlineData(true, "Godkjent", true)]
    public async Task EligibleAsync_ChecksPublicAccountRequirements(
        bool confirmed,
        string approvalStatus,
        bool expected)
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();
        var service = CreateService(context);

        var account = new Account
        {
            account_type = "Public",
            email = "public@example.com",
            email_confirmed = confirmed
        };

        var organization = new PublicOrganization
        {
            organization_name = "Testkommune",
            organization_number = "123456785",
            approval_status = approvalStatus
        };

        context.PublicActorAccounts.Add(new PublicActorAccount
        {
            Account = account,
            PublicOrganization = organization
        });

        await context.SaveChangesAsync();

        // Act
        var result = await service.EligibleAsync(account);

        // Assert
        Assert.Equal(expected, result);
    }

    // Test 7:
    // En offentlig konto uten organisasjon skal avvises.
    [Fact]
    public async Task EligibleAsync_RejectsPublicAccountWithoutOrganization()
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();
        var service = CreateService(context);

        var account = new Account
        {
            account_id = 100,
            account_type = "Public",
            email_confirmed = true
        };

        // Act
        var result = await service.EligibleAsync(account);

        // Assert
        Assert.False(result);
    }

    // Test 8:
    // Tokens skal bare opprettes for tillatte formål.
    [Fact]
    public async Task CreateTokenAsync_RejectsInvalidPurpose()
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();
        var service = CreateService(context);
        var account = await context.Accounts.FindAsync(1);

        // Act og Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateTokenAsync(account!, "InvalidPurpose"));

        Assert.Empty(context.AccountTokens);
    }

    // Test 9–10:
    // Kontrollerer lagring av token, utløpstid og hashing.
    [Theory]
    [InlineData("PasswordReset", "/Account/NewPassword?token=")]
    [InlineData("EmailConfirmation", "/Login/Confirm?token=")]
    public async Task CreateTokenAsync_StoresHashedToken(
        string purpose,
        string expectedPrefix)
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();
        var service = CreateService(context);
        var account = await context.Accounts.FindAsync(1);

        var before = DateTime.UtcNow;

        // Act
        var result = await service.CreateTokenAsync(
            account!, purpose);

        // Assert
        Assert.StartsWith(expectedPrefix, result.Value);

        var rawToken = result.Value.Substring(expectedPrefix.Length);

        context.ChangeTracker.Clear();

        var savedToken = await context.AccountTokens.SingleAsync();

        Assert.Equal(purpose, savedToken.purpose);
        Assert.Equal(account!.account_id, savedToken.account_id);
        Assert.Equal(account.security_stamp, savedToken.security_stamp);

        Assert.NotEqual(rawToken, savedToken.token_hash);
        Assert.Equal(AccountService.Hash(rawToken), savedToken.token_hash);

        Assert.InRange(
            savedToken.expires_at,
            before.AddMinutes(14),
            DateTime.UtcNow.AddMinutes(16));

        Assert.Null(savedToken.used_at);
    }

    // Oppretter tjenesten i lokal testmodus.
    // Ingen virkelige e-poster sendes.
    private static AccountService CreateService(
        ApplicationDbContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["LocalPreview"] = "true"
                })
            .Build();

        return new AccountService(context, configuration);
    }
}