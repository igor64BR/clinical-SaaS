## ADDED Requirements

### Requirement: Agenda atualiza sozinha

Agenda e Minha agenda SHALL recarregar ao receber `agendaChanged` da unidade ativa para o dia mostrado, com debounce de 500 ms, e ao reconectar. Sem conexao por mais de 10 s SHALL mostrar aviso discreto.

#### Scenario: Outra sessao cria consulta

- **GIVEN** secretaria com agenda de hoje aberta
- **WHEN** outra sessao cria consulta hoje na mesma unidade
- **THEN** consulta aparece sem recarregar pagina

#### Scenario: Outro dia

- **GIVEN** agenda mostrando amanha
- **WHEN** chega `agendaChanged` de hoje
- **THEN** agenda nao recarrega
