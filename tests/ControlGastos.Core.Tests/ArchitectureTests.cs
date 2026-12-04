using System.Reflection;

namespace ControlGastos.Core.Tests;

public class ArchitectureTests
{
    [Theory]
    [InlineData("ControlGastos.Infrastructure")]
    [InlineData("ControlGastos.Api")]
    [InlineData("Npgsql")]
    [InlineData("Dapper")]
    [InlineData("dbup")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Extensions.Identity")]
    [InlineData("Microsoft.IdentityModel")]
    [InlineData("System.IdentityModel")]
    public void Core_does_not_use(string forbiddenAssembly)
    {
        // The compiler only records references that the code actually uses.
        var usedAssemblies = Assembly.Load("ControlGastos.Core")
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name!);

        Assert.DoesNotContain(usedAssemblies, name =>
            name.StartsWith(forbiddenAssembly, StringComparison.OrdinalIgnoreCase));
    }
}
