using System.Reflection;
using Library.Api.Controllers;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Library.Tests.Unit;

/// <summary>
/// Enforces the approved layered-architecture dependency direction and MVC boundaries.
/// </summary>
public class ArchitectureDependencyTests
{
    [Fact]
    public void Domain_MustNotReferenceOtherApplicationProjects()
    {
        var refs = typeof(Member).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.DoesNotContain("Library.Application", refs);
        Assert.DoesNotContain("Library.Infrastructure", refs);
        Assert.DoesNotContain("Library.Api", refs);
    }

    [Fact]
    public void Application_MustReferenceOnlyDomainAmongLibraryProjects()
    {
        var refs = typeof(IClock).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.DoesNotContain("Library.Infrastructure", refs);
        Assert.DoesNotContain("Library.Api", refs);
        Assert.DoesNotContain("Npgsql", refs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", refs);
    }

    [Fact]
    public void Infrastructure_MustNotReferenceApi()
    {
        var refs = typeof(LibraryDbContext).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("Library.Domain", refs);
        Assert.Contains("Library.Application", refs);
        Assert.DoesNotContain("Library.Api", refs);
    }

    [Fact]
    public void Controllers_MustNotDependDirectlyOnLibraryDbContext()
    {
        var controllerTypes = typeof(HealthController).Assembly
            .GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        Assert.NotEmpty(controllerTypes);

        foreach (var controller in controllerTypes)
        {
            var ctorParams = controller
                .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .SelectMany(c => c.GetParameters())
                .Select(p => p.ParameterType);

            Assert.DoesNotContain(typeof(LibraryDbContext), ctorParams);
        }
    }
}
