using Reachout.DataAccess;
using Reachout.Models.Entities;
using Reachout.Services;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Reachout.Tests;

[Trait("Category", "MariaDbIntegration")]
public class WorkflowServiceTests : IAsyncLifetime
{
    private ApplicationDbContext context = null!;
    private WorkflowService service = null!;

    private Resource resource = null!;
    private ResourceNeed need = null!;

    private Account owner = null!;
    private Account actor = null!;

    private DateTime start;
    private DateTime end;

    private bool databaseCreated;

    // Oppretter en isolert testdatabase før hver test.
    public async Task InitializeAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(
            "REACHOUT_TEST_DB");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "REACHOUT_TEST_DB må peke på en lokal testserver.");
        }

        var connection = new MySqlConnectionStringBuilder(
            connectionString)
        {
            Database = $"reachout_test_{Guid.NewGuid():N}"
        };

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseMySql(
                connection.ConnectionString,
                new MariaDbServerVersion(new Version(11, 8, 0)))
            .Options;

        context = new ApplicationDbContext(options);

        databaseCreated = await context.Database.EnsureCreatedAsync();

        if (!databaseCreated)
        {
            throw new InvalidOperationException(
                "Kunne ikke opprette en ny isolert testdatabase.");
        }

        service = new WorkflowService(context);

        start = DateTime.Today.AddDays(2).AddHours(10);
        end = start.AddHours(4);

        await SeedTestData();
    }

    // Oppretter kontoer, ressurs, behov og tilgjengelighet.
    private async Task SeedTestData()
    {
        owner = new Account
        {
            account_type = "Private",
            email = "owner@example.test",
            contact_name = "Ressurseier",
            phone = "12345678",
            password_hash = "test-only"
        };

        actor = new Account
        {
            account_type = "Public",
            email = "actor@example.test",
            contact_name = "Offentlig aktør",
            email_confirmed = true,
            password_hash = "test-only"
        };

        var provider = new ProviderAccount
        {
            Account = owner,
            contact_name = "Ressurseier",
            provider_type = "Privatperson",
            phone = "12345678",
            address = "Kristiansand"
        };

        var publicActor = new PublicActorAccount
        {
            Account = actor,
            permission = "Beredskapsansatt",

            PublicOrganization = new PublicOrganization
            {
                organization_name = "Testkommune",
                organization_number = "123456785",
                approval_status = "Godkjent",
                contact_email = "kontakt@example.test",
                contact_name = "Kontaktperson",
                email_domain = "example.test"
            }
        };

        context.ProviderAccounts.Add(provider);
        context.PublicActorAccounts.Add(publicActor);

        await context.SaveChangesAsync();

        resource = new Resource
        {
            ProviderAccount = provider,
            resource_type_id = 1,
            resource_name = "Traktor",
            description = "Traktor til beredskap",
            contact_details = "12345678",
            verification_status = "Pending",
            availability_status = "Tilgjengelig nå",

            Location = new Location
            {
                address_or_area = "Kristiansand",
                latitude = 58.15m,
                longitude = 8.00m
            }
        };

        need = new ResourceNeed
        {
            PublicActorAccount = publicActor,
            resource_type_id = 1,
            title = "Behov for traktor",
            description = "Trenger traktor til beredskap",
            status = "Ny",
            required_start = start.AddHours(-1),
            required_end = end.AddHours(2),

            Location = new Location
            {
                address_or_area = "Kristiansand",
                latitude = 58.16m,
                longitude = 8.01m
            }
        };

        context.Resources.Add(resource);
        context.ResourceNeeds.Add(need);

        await context.SaveChangesAsync();

        context.AvailabilityPeriods.Add(new Availability
        {
            resource_id = resource.resource_id,
            available_from = start,
            available_to = end
        });

        await context.SaveChangesAsync();
    }

    // Test 1–7:
    // Tester forskjellige ugyldige reservasjonsforespørsler.
    [Theory]
    [InlineData(
        "MissingResource",
        "Velg en tilgjengelig ressurs og ett av dine åpne behov.")]

    [InlineData(
        "ArchivedResource",
        "Velg en tilgjengelig ressurs og ett av dine åpne behov.")]

    [InlineData(
        "UnavailableResource",
        "Velg en tilgjengelig ressurs og ett av dine åpne behov.")]

    [InlineData(
        "ExpiredDeadline",
        "Svarfristen for behovet er utløpt.")]

    [InlineData(
        "InvalidTime",
        "Velg et fremtidig tidsrom med slutt etter start.")]

    [InlineData(
        "WrongCategory",
        "Velg samme kategori og et tidsrom innenfor behovets periode.")]

    [InlineData(
        "OutsideAvailability",
        "Tidsrommet er utenfor ressursens tilgjengelighet.")]

    public async Task RequestAsync_RejectsInvalidRequests(
        string scenario,
        string expectedError)
    {
        // Arrange
        var resourceId = resource.resource_id;
        var requestStart = start.AddHours(1);
        var requestEnd = start.AddHours(2);

        switch (scenario)
        {
            case "MissingResource":
                resourceId = int.MaxValue;
                break;

            case "ArchivedResource":
                resource.archived = true;
                break;

            case "UnavailableResource":
                resource.availability_status = "Ikke tilgjengelig";
                break;

            case "ExpiredDeadline":
                need.deadline = DateTime.Now.AddDays(-1);
                break;

            case "InvalidTime":
                requestEnd = requestStart.AddHours(-1);
                break;

            case "WrongCategory":
                need.ResourceType = await context.ResourceTypes
                    .SingleAsync(type => type.resource_type_id == 2);
                break;

            case "OutsideAvailability":
                requestStart = end;
                requestEnd = end.AddHours(1);
                break;
        }

        await context.SaveChangesAsync();

        // Act
        var result = await service.RequestAsync(
            resourceId,
            need.resource_need_id,
            actor.account_id,
            requestStart,
            requestEnd,
            "Testforespørsel");

        // Assert
        Assert.Equal(expectedError, result);
        Assert.Empty(await context.Reservations.ToListAsync());
        Assert.Empty(await context.ResourceMatches.ToListAsync());
    }

    // Test 8:
    // En gyldig forespørsel skal lagres sammen med ressurskoblingen.
    [Fact]
    public async Task RequestAsync_CreatesValidReservation()
    {
        // Arrange
        var requestStart = start.AddHours(1);
        var requestEnd = start.AddHours(2);

        // Act
        var result = await service.RequestAsync(
            resource.resource_id,
            need.resource_need_id,
            actor.account_id,
            requestStart,
            requestEnd,
            "Trenger traktoren");

        // Assert
        Assert.Null(result);

        context.ChangeTracker.Clear();

        var reservation = await context.Reservations
            .Include(item => item.ResourceMatch)
            .SingleAsync();

        Assert.Equal(
            "Venter på svar",
            reservation.reservation_status);

        Assert.Equal(
            resource.resource_id,
            reservation.ResourceMatch.resource_id);

        Assert.Equal(
            need.resource_need_id,
            reservation.ResourceMatch.resource_need_id);

        Assert.Equal(requestStart, reservation.requested_start);
        Assert.Equal(requestEnd, reservation.requested_end);

        Assert.Equal("Trenger traktoren", reservation.message);
    }

    [Fact]
    public async Task RequestAsync_CreatesReservationWithoutNeed()
    {
        var result = await service.RequestAsync(resource.resource_id, null, actor.account_id,
            start.AddHours(1), start.AddHours(2), "Uten behov");

        Assert.Null(result);
        context.ChangeTracker.Clear();
        var reservation = await context.Reservations.Include(item => item.ResourceMatch).SingleAsync();
        Assert.Null(reservation.ResourceMatch.resource_need_id);
        Assert.Equal("Venter på svar", reservation.reservation_status);
    }

    // Test 9:
    // En godtatt reservasjon skal hindre dobbeltbooking.
    [Fact]
    public async Task RequestAsync_RejectsOverlappingReservation()
    {
        // Arrange
        var firstResult = await service.RequestAsync(
            resource.resource_id,
            need.resource_need_id,
            actor.account_id,
            start.AddHours(1),
            start.AddHours(3),
            "Første forespørsel");

        Assert.Null(firstResult);

        var reservation = await context.Reservations.SingleAsync();

        var response = await service.RespondAsync(
            reservation.reservation_id,
            owner.account_id,
            true,
            "Godtatt");

        Assert.Null(response);

        // Act
        var secondResult = await service.RequestAsync(
            resource.resource_id,
            null,
            actor.account_id,
            start.AddHours(2),
            start.AddHours(4),
            "Overlappende forespørsel");

        // Assert
        Assert.Equal(
            "Tidsrommet overlapper en reservasjon eller din eksisterende forespørsel.",
            secondResult);

        var saved = await context.Reservations.SingleAsync();

        Assert.Equal("Godtatt", saved.reservation_status);

        var savedNeed = await context.ResourceNeeds.SingleAsync();

        Assert.Equal("Tildelt", savedNeed.status);
    }

    // Test 10:
    // Kun eieren kan godta en forespørsel som leverandør.
    [Fact]
    public async Task RespondAsync_RejectsWrongResourceOwner()
    {
        // Arrange
        var request = await service.RequestAsync(
            resource.resource_id,
            need.resource_need_id,
            actor.account_id,
            start.AddHours(1),
            start.AddHours(2),
            "Testforespørsel");

        Assert.Null(request);

        var reservation = await context.Reservations.SingleAsync();

        // Act
        var result = await service.RespondAsync(
            reservation.reservation_id,
            actor.account_id,
            true,
            "Godtatt");

        // Assert
        Assert.Equal("Ingen gyldig endring.", result);

        var saved = await context.Reservations.SingleAsync();

        Assert.Equal("Venter på svar", saved.reservation_status);
    }

    // Test 11–13:
    // Ugyldige tilgjengelighetsperioder skal avvises.
    [Theory]
    [InlineData(
        "InvalidTime",
        "Velg en fremtidig periode med slutt etter start.")]

    [InlineData(
        "WrongOwner",
        "Ingen tilgang til bidraget.")]

    [InlineData(
        "Overlapping",
        "Perioden overlapper en eksisterende periode.")]

    public async Task AddPeriodAsync_RejectsInvalidPeriods(
        string scenario,
        string expectedError)
    {
        // Arrange
        var accountId = owner.account_id;
        var periodStart = end.AddHours(1);
        var periodEnd = end.AddHours(2);

        switch (scenario)
        {
            case "InvalidTime":
                periodEnd = periodStart.AddHours(-1);
                break;

            case "WrongOwner":
                accountId = actor.account_id;
                break;

            case "Overlapping":
                periodStart = start.AddHours(1);
                periodEnd = start.AddHours(2);
                break;
        }

        // Act
        var result = await service.AddPeriodAsync(
            resource.resource_id,
            accountId,
            false,
            periodStart,
            periodEnd);

        // Assert
        Assert.Equal(expectedError, result);

        Assert.Equal(
            1,
            await context.AvailabilityPeriods.CountAsync());
    }

    // Test 14:
    // Perioder som møtes i endepunktet
    // skal ikke regnes som overlappende.
    [Fact]
    public async Task AddPeriodAsync_AllowsAdjacentPeriods()
    {
        // Arrange
        var periodStart = end;
        var periodEnd = end.AddHours(2);

        // Act
        var result = await service.AddPeriodAsync(
            resource.resource_id,
            owner.account_id,
            false,
            periodStart,
            periodEnd);

        // Assert
        Assert.Null(result);

        context.ChangeTracker.Clear();

        var periods = await context.AvailabilityPeriods
            .OrderBy(period => period.available_from)
            .ToListAsync();

        Assert.Equal(2, periods.Count);

        Assert.Equal(
            periods[0].available_to,
            periods[1].available_from);
    }

    // Fjerner kun den unike testdatabasen
    // som denne testinstansen opprettet.
    public async Task DisposeAsync()
    {
        if (context != null)
        {
            try
            {
                if (databaseCreated)
                {
                    await context.Database.EnsureDeletedAsync();
                }
            }
            finally
            {
                await context.DisposeAsync();
            }
        }
    }
}