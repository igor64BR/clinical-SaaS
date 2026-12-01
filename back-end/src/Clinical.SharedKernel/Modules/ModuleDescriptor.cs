namespace Clinical.SharedKernel.Modules;

/// <summary>Identifies a monolith module registered in the host.</summary>
public sealed record ModuleDescriptor(string Code, bool IsSpecialty);
