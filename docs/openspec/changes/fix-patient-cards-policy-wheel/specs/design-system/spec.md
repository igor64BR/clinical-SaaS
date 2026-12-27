## ADDED Requirements

### Requirement: Campo de duracao por breakpoint

Escolha de duracao SHALL usar `app-duration-field`: roleta de numero + unidade (horas, dias) abaixo de 992 px e numero digitavel + seletor de unidade a partir de 992 px. Valor SHALL ser horas inteiras dentro da faixa do campo; roleta MUST NOT oferecer valor fora da faixa e desktop MUST limitar o digitado a faixa.

#### Scenario: Celular escolhe dias

- **GIVEN** faixa 0 a 168 h, viewport 360 px
- **WHEN** usuario gira unidade para dias e numero para 2
- **THEN** valor e 48 h e numero vai de 0 a 7

#### Scenario: Desktop digita acima do limite

- **GIVEN** viewport 1280 px, unidade horas
- **WHEN** usuario digita 200
- **THEN** campo fica em 168

#### Scenario: Troca de unidade preserva tempo

- **GIVEN** valor 24 horas
- **WHEN** usuario troca unidade para dias
- **THEN** campo mostra 1 dia; 36 horas arredondam para 2 dias
