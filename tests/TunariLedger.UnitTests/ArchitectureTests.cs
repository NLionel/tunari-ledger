using System.Reflection;
using System.Text.Json;
using Xunit;

namespace TunariLedger.UnitTests;

public sealed class ArchitectureTests
{
    private const string Domain = "TunariLedger.Domain";
    private const string Application = "TunariLedger.Application";
    private const string Infrastructure = "TunariLedger.Infrastructure";

    [Fact]
    public void Domain_depends_only_on_the_base_class_library()
    {
        AssertNoViolations(Check(Domain, []));
    }

    [Fact]
    public void Application_depends_only_on_Domain()
    {
        AssertNoViolations(Check(Application, [Domain]));
    }

    [Fact]
    public void Control_Infrastructure_breaks_the_Application_rule()
    {
        var violations = Check(Infrastructure, [Domain]);

        Assert.Contains("declared: Microsoft.AspNetCore.Identity.EntityFrameworkCore", violations);
        Assert.Contains("declared: Npgsql.EntityFrameworkCore.PostgreSQL", violations);
    }

    [Fact]
    public void Control_compiled_references_report_xUnit()
    {
        var violations = CompiledReferenceViolations("TunariLedger.UnitTests", []);

        Assert.Contains(violations, violation => violation.StartsWith("compiled: xunit.", StringComparison.Ordinal));
    }

    private static void AssertNoViolations(List<string> violations)
    {
        if (violations.Count > 0)
        {
            Assert.Fail("Forbidden references:" + Environment.NewLine + string.Join(Environment.NewLine, violations));
        }
    }

    // Both parts are needed: the compiler omits references that are declared but not used.
    private static List<string> Check(string assemblyName, string[] allowed) =>
    [
        .. DeclaredDependencyViolations(assemblyName, allowed),
        .. CompiledReferenceViolations(assemblyName, allowed),
    ];

    private static List<string> DeclaredDependencyViolations(string assemblyName, string[] allowed)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TunariLedger.UnitTests.deps.json");
        using var deps = JsonDocument.Parse(File.ReadAllText(path));

        var targetName = deps.RootElement.GetProperty("runtimeTarget").GetProperty("name").GetString()!;
        var libraries = deps.RootElement.GetProperty("targets").GetProperty(targetName).EnumerateObject();

        // Single throws when the entry is missing, so the check can never pass silently.
        var library = libraries.Single(entry => entry.Name.StartsWith(assemblyName + "/", StringComparison.Ordinal));

        if (!library.Value.TryGetProperty("dependencies", out var dependencies))
        {
            return [];
        }

        return dependencies.EnumerateObject()
            .Where(dependency => !allowed.Contains(dependency.Name))
            .Select(dependency => "declared: " + dependency.Name)
            .ToList();
    }

    private static List<string> CompiledReferenceViolations(string assemblyName, string[] allowed)
    {
        var baseLibraryDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        return Assembly.Load(new AssemblyName(assemblyName))
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !allowed.Contains(name) && !File.Exists(Path.Combine(baseLibraryDirectory, name + ".dll")))
            .Select(name => "compiled: " + name)
            .ToList();
    }
}
