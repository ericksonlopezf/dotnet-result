// Copyright © Erickson Lopez. MIT License.
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Xunit;

namespace EricksonLopez.Result.Serialization.Generators.Tests;

public class ResultMetricsVersionGeneratorTests
{
    [Fact]
    public void SerializationGeneratorsAssembly_DoesNotExport_ResultMetricsVersionGenerator()
    {
        var generatorTypes = typeof(ResultJsonConverterGenerator).Assembly
            .GetTypes()
            .Where(t => t.GetCustomAttributes<GeneratorAttribute>().Any())
            .ToList();

        generatorTypes.Should().ContainSingle()
            .Which.Should().Be<ResultJsonConverterGenerator>();
    }

    [Fact]
    public void Running_ResultJsonConverterGenerator_DoesNotEmit_ResultMetricsVersionConstants()
    {
        var source = @"
namespace MyApp;

public class OrderDto { public int Id { get; set; } }

[JsonSerializable(typeof(Result<OrderDto>))]
public partial class AppJsonContext : JsonSerializerContext
{
}
";
        var (sources, diagnostics) = GeneratorTestHelper.RunGenerator<ResultJsonConverterGenerator>(source);

        diagnostics.Should().BeEmpty();
        sources.Should().NotContain(s => s.HintName == "ResultMetricsVersionConstants.g.cs");
    }
}

