## ADDED Requirements

### Requirement: Banco preparado pelo compose

Compose SHALL criar roles no init do Postgres e rodar migrations por servico `migrate` antes do `back` (D-86, D-87).

#### Scenario: Primeira subida

- **GIVEN** volume do Postgres vazio
- **WHEN** `docker compose up`
- **THEN** roles `clinical_migrator`, `clinical_app` e `clinical_platform` existem, migrations aplicadas e `back` conecta como `clinical_app`

### Requirement: Seed por comando

Ambiente dev SHALL ter comando unico de seed (RNF-DEV-04).

#### Scenario: Dev novo

- **WHEN** dev roda `docker compose --profile seed run --rm seed`
- **THEN** banco fica com organizacoes e unidades de exemplo
