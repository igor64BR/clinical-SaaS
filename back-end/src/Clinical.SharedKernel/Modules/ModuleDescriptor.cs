namespace Clinical.SharedKernel.Modules;

/// <summary>Identifica um modulo do monolito registrado no host.</summary>
public sealed record ModuleDescriptor(string Code, bool IsSpecialty);
