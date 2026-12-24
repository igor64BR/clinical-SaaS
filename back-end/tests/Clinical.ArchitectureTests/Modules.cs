using System.Reflection;

namespace Clinical.ArchitectureTests;

internal static class Modules
{
    public const string Specialty = "Dentistry";

    public static readonly string[] All =
        ["Identity", "Organizations", "Patients", "Catalog", "Scheduling", "Payments", "Notifications", "MedicalRecords", "Dentistry", "Indicators", "Audit", "Platform", "PublicSearch"];

    public static IEnumerable<string> Core => All.Where(m => m != Specialty);

    public static Assembly Implementation(string module) => Assembly.Load($"Clinical.{module}");

    public static string ProjectFile(string module) =>
        Path.Combine(BackEndRoot(), "src", "Modules", module, $"Clinical.{module}", $"Clinical.{module}.csproj");

    private static string BackEndRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Clinical.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Clinical.slnx not found.");
    }
}
