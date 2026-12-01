## Context

Monolito modular .NET 10 (D-36, D-53). Repo vazio de codigo.

## Decisions

- Layout: `back-end/src/Clinical.Api`, `back-end/src/Clinical.SharedKernel`, `back-end/src/Modules/<Sigla>/Clinical.<Sigla>` e `Clinical.<Sigla>.Contracts`, `back-end/tests/*`.
- Nome de pasta/projeto usa nome completo em ingles (`Clinical.Identity`, `Clinical.Dentistry`). Sigla curta colide com palavra reservada (`Not`, CA1716) e le mal. Sigla da secao 4 vive no `ModuleDescriptor`. Mapa: IAM=Identity, ORG=Organizations, PAC=Patients, CAT=Catalog, AGE=Scheduling, PAG=Payments, NOT=Notifications, PRO=MedicalRecords, ODO=Dentistry, IND=Indicators, AUD=Audit, BUS=PublicSearch.
- Cada modulo expoe `Add<Sigla>Module(IServiceCollection)`. Host chama todos. Sem logica.
- Referencia entre modulos: so para `.Contracts`. Nucleo nunca referencia ODO nem ODO.Contracts.
- `.slnx` (formato novo do SDK 10). `RestorePackagesWithLockFile=true`; CI usa `--locked-mode`.
- `TreatWarningsAsErrors`, `Nullable`, `ImplicitUsings` em `Directory.Build.props`.
- Health ready checa PostgreSQL via connection string `ConnectionStrings:Postgres`. Sem connection string: ready falha, live segue ok.
- Integracao usa `WebApplicationFactory` + Testcontainers. Docker exigido no host e na CI (runner ubuntu tem).

## Risks / Trade-offs

- 24 projetos vazios aumentam tempo de build. Aceito: fronteira explicita desde o inicio (D-53).
- Testcontainers lento na CI. Mitigacao: um container por colecao.
