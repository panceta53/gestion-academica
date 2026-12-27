using System.Reflection;
using NetArchTest.Rules;
using Shouldly;

namespace Academic.ArchitectureTests;

// RNF-05
public class LayerDependencyTests
{
    [Theory]
    [InlineData("Academic.Domain", "Academic.Application,Academic.Infrastructure,Academic.Api,Microsoft.EntityFrameworkCore")]
    [InlineData("Academic.Application", "Academic.Infrastructure,Academic.Api,Microsoft.EntityFrameworkCore")]
    [InlineData("Academic.Infrastructure", "Academic.Api")]
    public void Layers_only_depend_inwards(string layer, string forbidden)
    {
        var result = Types.InAssembly(Assembly.Load(layer))
            .ShouldNot().HaveDependencyOnAny(forbidden.Split(','))
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
