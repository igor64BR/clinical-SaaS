using System.Xml.Linq;
using NetArchTest.Rules;

namespace Clinical.ArchitectureTests;

public sealed class ModuleBoundaryTests
{
    public static TheoryData<string> AllModules => [.. Modules.All];

    public static TheoryData<string> CoreModules => [.. Modules.Core];

    [Theory]
    [MemberData(nameof(AllModules))]
    public void Module_only_references_shared_kernel_and_contracts(string module)
    {
        var invalid = ProjectReferences(module)
            .Where(name => name != "Clinical.SharedKernel" && !name.EndsWith(".Contracts", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(invalid);
    }

    [Theory]
    [MemberData(nameof(CoreModules))]
    public void Core_module_project_does_not_reference_specialty(string module)
    {
        var invalid = ProjectReferences(module)
            .Where(name => name.StartsWith($"Clinical.{Modules.Specialty}", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(invalid);
    }

    [Theory]
    [MemberData(nameof(CoreModules))]
    public void Core_module_types_do_not_depend_on_specialty(string module)
    {
        var result = Types.InAssembly(Modules.Implementation(module))
            .ShouldNot()
            .HaveDependencyOn($"Clinical.{Modules.Specialty}")
            .GetResult();

        Assert.True(result.IsSuccessful, Failures(result));
    }

    [Theory]
    [MemberData(nameof(AllModules))]
    public void Module_assembly_does_not_reference_other_module_implementations(string module)
    {
        var implementations = Modules.All.Select(other => $"Clinical.{other}").ToHashSet();

        var invalid = Modules.Implementation(module)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(implementations.Contains)
            .ToList();

        Assert.Empty(invalid);
    }

    private static IEnumerable<string> ProjectReferences(string module) =>
        XDocument.Load(Modules.ProjectFile(module))
            .Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value));

    private static string Failures(NetArchTest.Rules.TestResult result) =>
        string.Join(", ", result.FailingTypeNames ?? []);
}
