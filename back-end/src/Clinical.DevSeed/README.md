# Seed de dev

Dados falsos para desenvolvimento. Roda so em `Development` e `Test`. Recusa `Production`.

```bash
docker compose --profile seed run --rm seed
# ou, no host (Postgres migrado e ConnectionStrings:Migrator definida):
dotnet run --project src/Clinical.DevSeed
```

Pode rodar varias vezes. Ids e dados nao mudam.

## Organizacoes

2 organizacoes, 2 unidades cada (`OrganizationsSeeder`, ordem 100).

## Organizacoes da plataforma

`PlatformSeeder` (ordem 250): 6 clinicas com nomes realistas (Sorriso Vivo, Odonto Vida, Instituto Dental Moreira, Bem Dentes - suspensa, Dra. Helena Prado, OdontoCare Campinas), 1 a 3 unidades e equipe pequena cada. Servem a lista, ao detalhe e ao suporte do super admin e aos prints. Usuarios `@<clinica>.test` com a senha unica de dev. Ids deterministicos.

## Usuarios

Senha unica de dev para todos: `Password@123`. So existe aqui e na constante `IdentitySeeder.DefaultPassword`. Nunca vai para log.

| E-mail                      | Papel                                                         |
| --------------------------- | ------------------------------------------------------------- |
| `paciente@test.com`         | paciente (sem vinculo de equipe)                              |
| `secretaria@test.com`       | secretario na unidade 1 da org 1                              |
| `clinico@test.com`          | clinico na unidade 1 da org 1                                 |
| `clinico.pendente@test.com` | clinico na unidade 1 da org 1, registro CRO-ES 34567 pendente |
| `clinico.inativo@test.com`  | clinico na unidade 1 da org 1, registro CRO-SP 45678 inativo  |
| `admin@test.com`            | admin nas unidades 1 e 2 da org 1                             |
| `admin2@test.com`           | admin na unidade 1 da org 2                                   |
| `superadmin@test.com`       | super admin (flag global, sem vinculo)                        |
| `multipapel@test.com`       | clinico na unidade 1 e admin na unidade 2 (org 1)             |
| `multiorg@test.com`         | secretario na org 1 (unidade 1) e na org 2 (unid 1)           |

Registro profissional (RF-IAM-14): `clinico` (CRO-ES 12345) e `multipapel` (CRO-ES 23456) ativos; `clinico.pendente` e `clinico.inativo` demonstram os outros estados na tela de equipe.

Login: `POST /api/auth/login` com `{ "email", "password" }`.

## Agenda

Expediente do clinico da org 1 na unidade 1: segunda a sexta, 08:00-12:00 e 14:00-18:00, fuso da unidade (`SchedulingSeeder`, ordem 500). Sem consultas semeadas: datas relativas nao cabem em seed fixo. Os servicos do `CatalogSeeder` ja estao habilitados para esse clinico. Uma consulta concluida (2026-01-05) do paciente `adult1` com o clinico libera o prontuario dele (RN-23).

## Prontuario

`MedicalRecordsSeeder` (ordem 600): prontuario do paciente `adult1` da org 1 com anamnese odontologica provisoria v1 (alergia a penicilina) e 2 evolucoes do clinico. Leitura so pelo `clinico@test.com` na unidade 1.

`PaymentsSeeder` (ordem 650): cobranca da consulta concluida semeada (R$ 150,00), pagamento de R$ 100,00 em dinheiro e estorno parcial de R$ 20,00, na unidade 1 da org 1. Leitura so por secretaria e admin.

`IndicatorsDemoSeeder` (ordem 660): ate 150 dias de consultas passadas (dias uteis, 1 a 3 por dia) do clinico da org 1 na unidade 1, com concluidas, canceladas pelo paciente, canceladas pela clinica e faltas, mais cobranca e pagamento das concluidas (alguns parciais, alguns estornos). As datas partem do dia do primeiro seed; os ids sao fixos e a segunda execucao nao muda nada. Alimenta o painel de indicadores. So 4 pacientes: filtros de admin por clinico ou servico caem na supressao k<5.

`PrivacySeeder` (ordem 800): vincula `paciente@test.com` ao paciente `adult1` da org 1 (mesmo e-mail), com termos e politica v1 aceitos e um pedido de correcao aberto (prazo de 15 dias).

`DentistrySeeder` (ordem 700): catalogo padrao de procedimentos em cada uma das 4 unidades (`DefaultProcedureCatalog`) e odontograma do paciente `adult1` da org 1 (carie no 36-O, ausente no 18), ligado as evolucoes semeadas do prontuario. Mais o plano v1 ativo do mesmo paciente: restauracao 36-O (etapa 1) e profilaxia (etapa 2).

## Convites

`InvitationsSeeder` (ordem 250): dois convites pendentes da org 1, enviados por `admin@test.com`: `joana.martins@example.com` (secretaria, unidade 1) e `ricardo.almeida@example.com` (clinico, unidade 2). Os tokens sao fixos, so para dev. Para tentar o aceite: `InvitationsSeeder.TokenOf("joana")` ou `TokenOf("ricardo")` em `GET /api/invitations/accept/{token}`. Cada convite vale 7 dias a partir do seed.
