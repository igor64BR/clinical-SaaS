## ADDED Requirements

### Requirement: Destino Pacientes

Shell SHALL mostrar destino Pacientes para quem tem `patients.read` e MUST esconder para os demais.

#### Scenario: Secretario ve Pacientes

- **GIVEN** secretario logado
- **THEN** menu mostra Pacientes

## MODIFIED Requirements

### Requirement: Entrada sem 403

Entrada no shell SHALL abrir destino inicial do papel: secretario -> Pacientes; clinico -> Agenda; admin -> Painel. Varios papeis: precedencia clinico > admin > secretario. Destino inicial ainda nao construido ou sem permissao SHALL cair na tela Inicio neutra (org, unidade ativa, frase curta). Paciente e plataforma SHALL abrir primeiro destino construido permitido, senao Inicio. Entrada MUST NOT cair em 403.

#### Scenario: Secretario entra em Pacientes

- **GIVEN** `secretaria@` com `patients.read`
- **WHEN** entra
- **THEN** abre Pacientes

#### Scenario: Destino do papel ainda nao construido

- **GIVEN** `clinico@` (Agenda nao construida)
- **WHEN** entra
- **THEN** abre Inicio; sem 403

#### Scenario: Perfil sem destino construido

- **GIVEN** `paciente@` ou `superadmin@`
- **WHEN** entra
- **THEN** abre Inicio; sem 403

#### Scenario: Admin com Unidades

- **GIVEN** `admin@` (Painel nao construido; Unidades construida)
- **WHEN** entra
- **THEN** abre Inicio, nao Unidades; Unidades segue no menu
