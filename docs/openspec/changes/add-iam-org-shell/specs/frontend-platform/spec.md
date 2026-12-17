## ADDED Requirements

### Requirement: E2E e mock tipado

Toda change com tela SHALL ter ao menos 1 jornada Playwright contra compose real com seed (D-94, RNF-DEV-06), em 360 px e 1280 px. MSW SHALL ser usado so em teste de componente e dev offline, com handlers tipados pelo cliente gerado (D-85). MSW MUST NOT entrar no build de producao.

#### Scenario: Jornada do admin

- **GIVEN** compose com `migrate` e `seed`
- **WHEN** Playwright roda a jornada login > org > unidade > criar unidade > sair
- **THEN** passa em 360 e 1280; trace salvo em falha

#### Scenario: Handler fora do contrato

- **WHEN** handler MSW devolve corpo incompativel com `types.gen.ts`
- **THEN** `tsc` falha no lint/build
