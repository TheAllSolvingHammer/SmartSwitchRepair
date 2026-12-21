using System.Reflection;
using Xunit;

namespace SmartSwitchRepair.Core.Tests;

/// <summary>Keeps Core free of outside dependencies.</summary>
public sealed class ArchitectureTests
{
    [Fact]
    public void Core_depends_only_on_the_dotnet_runtime()
    {
        var core = Assembly.Load("SmartSwitchRepair.Core");

        Assert.All(
            core.GetReferencedAssemblies(),
            reference => Assert.StartsWith("System.", reference.Name));
    }
}
