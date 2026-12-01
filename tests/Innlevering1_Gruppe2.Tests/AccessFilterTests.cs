using System.Security.Claims;
using Reachout.Models.Entities;
using Reachout.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reachout.Tests;

public class AccessFilterTests
{
    // Test 1–4:
    // Brukere med lesetilgang skal ikke kunne
    // utføre handlinger som krever mer tilgang.
    [Theory]
    [InlineData("POST", "Needs", "Create")]
    [InlineData("POST", "Requests", "Respond")]
    [InlineData("GET", "Exports", "Index")]
    [InlineData("GET", "Needs", "Edit")]
    public async Task AccessFilter_BlocksReadOnlyUser(
        string method,
        string controllerName,
        string actionName)
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();

        var account = new Account
        {
            account_type = "Public",
            email = "readonly@example.com",
            email_confirmed = true
        };

        context.PublicActorAccounts.Add(new PublicActorAccount
        {
            Account = account,
            permission = "Lesetilgang",
            PublicOrganization = new PublicOrganization
            {
                organization_name = "Testkommune",
                organization_number = "123456785",
                approval_status = "Godkjent"
            }
        });

        await context.SaveChangesAsync();

        var configuration = new ConfigurationBuilder().Build();

        using var provider = new ServiceCollection()
            .BuildServiceProvider();

        var service = new AccountService(context, configuration);

        var filter = new AccessFilter(
            context,
            service,
            provider.GetRequiredService<IServiceScopeFactory>());

        var executionContext = CreateExecutionContext(
            account,
            "Lesetilgang",
            method,
            controllerName,
            actionName);

        var actionWasCalled = false;

        // Act
        await filter.OnActionExecutionAsync(
            executionContext,
            () =>
            {
                actionWasCalled = true;

                return Task.FromResult(
                    new ActionExecutedContext(
                        executionContext,
                        executionContext.Filters,
                        executionContext.Controller));
            });

        // Assert
        Assert.IsType<ForbidResult>(executionContext.Result);
        Assert.False(actionWasCalled);
    }

    // Test 5–6:
    // Tillatte GET-handlinger skal kunne gjennomføres.
    [Theory]
    [InlineData("Lesetilgang", "Details")]
    [InlineData("Beredskapsansatt", "Edit")]
    public async Task AccessFilter_AllowsPermittedActions(
        string permission,
        string actionName)
    {
        // Arrange
        await using var context = TestDatabase.CreateContext();

        var account = new Account
        {
            account_type = "Public",
            email = "employee@example.com",
            email_confirmed = true
        };

        context.PublicActorAccounts.Add(new PublicActorAccount
        {
            Account = account,
            permission = permission,
            PublicOrganization = new PublicOrganization
            {
                organization_name = "Testkommune",
                organization_number = "123456785",
                approval_status = "Godkjent"
            }
        });

        await context.SaveChangesAsync();

        var configuration = new ConfigurationBuilder().Build();

        using var provider = new ServiceCollection()
            .BuildServiceProvider();

        var filter = new AccessFilter(
            context,
            new AccountService(context, configuration),
            provider.GetRequiredService<IServiceScopeFactory>());

        var executionContext = CreateExecutionContext(
            account,
            permission,
            "GET",
            "Needs",
            actionName);

        var actionWasCalled = false;

        // Act
        await filter.OnActionExecutionAsync(
            executionContext,
            () =>
            {
                actionWasCalled = true;

                return Task.FromResult(
                    new ActionExecutedContext(
                        executionContext,
                        executionContext.Filters,
                        executionContext.Controller));
            });

        // Assert
        Assert.True(actionWasCalled);
        Assert.Null(executionContext.Result);
    }

    // Hjelpemetode som simulerer en innlogget bruker
    // og en HTTP-forespørsel.
    private static ActionExecutingContext CreateExecutionContext(
        Account account,
        string permission,
        string method,
        string controllerName,
        string actionName)
    {
        var httpContext = new DefaultHttpContext();

        httpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        account.account_id.ToString()),

                    new Claim(
                        ClaimTypes.Role,
                        account.account_type),

                    new Claim(
                        "SecurityStamp",
                        account.security_stamp),

                    new Claim(
                        "Permission",
                        permission)
                },
                "TestAuthentication"));

        httpContext.Request.Method = method;

        var routeData = new RouteData();

        routeData.Values["controller"] = controllerName;
        routeData.Values["action"] = actionName;

        var actionContext = new ActionContext(
            httpContext,
            routeData,
            new ActionDescriptor());

        return new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            new object());
    }
}