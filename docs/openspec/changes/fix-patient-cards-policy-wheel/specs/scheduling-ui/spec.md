## MODIFIED Requirements

### Requirement: Politica de agenda na tela da unidade

Admin com `units.manage` SHALL editar modo do autoagendamento e antecedencia minima (0 a 168 h) da unidade com `app-duration-field` (horas ou dias). Valor valido SHALL ser o unico escolhivel; salvar envia horas inteiras. Sem permissao MUST NOT ver a tela.

#### Scenario: Antecedencia em dias

- **GIVEN** admin escolhe 2 dias
- **WHEN** salva
- **THEN** API recebe 48 horas e tela reabre mostrando 2 dias

#### Scenario: Antecedencia invalida

- **GIVEN** admin no desktop digita 200 horas
- **WHEN** sai do campo
- **THEN** campo fica em 168 e valor fora da faixa nunca e enviado

#### Scenario: Secretario

- **GIVEN** secretario da unidade
- **WHEN** navega pela unidade
- **THEN** nao ve Politica de agenda

### Requirement: Minhas consultas do paciente

Paciente SHALL ver as proprias consultas, proximas e passadas, no fuso da unidade, com servico, clinico, unidade e status, cada uma em cartao flutuante do DS. Tela MUST NOT mostrar dado clinico nem consulta de outro paciente.

#### Scenario: Paciente sem consultas

- **GIVEN** paciente ligado sem consulta
- **WHEN** abre Minhas consultas
- **THEN** mostra "Voce ainda nao tem consultas" e acao Nova consulta

#### Scenario: Conta sem cadastro ligado

- **GIVEN** conta de paciente sem cadastro no tenant
- **WHEN** abre Minhas consultas
- **THEN** API responde 403 e tela pede para falar com a clinica

#### Scenario: Cartao da consulta

- **GIVEN** paciente com consulta proxima e passada
- **WHEN** abre Minhas consultas
- **THEN** cada consulta e cartao `surface-raised` com sombra, sem borda
