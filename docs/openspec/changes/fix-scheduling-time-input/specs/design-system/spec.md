## ADDED Requirements

### Requirement: Campo de horario por breakpoint

Escolha de horario livre SHALL usar roleta (`app-time-wheel`) abaixo de 992 px e campo HH:mm digitavel com lista de horarios livres (`app-time-input`) a partir de 992 px (D-64). Ambos SHALL aceitar so horario livre da mesma lista.

#### Scenario: Desktop digita horario livre

- **WHEN** usuario em 1280 px digita 0930 e 09:30 esta livre
- **THEN** campo mostra 09:30 e horario fica escolhido

#### Scenario: Desktop digita horario ocupado

- **WHEN** usuario digita horario fora da lista
- **THEN** campo mostra erro "Horário indisponível" e escolha anterior fica

#### Scenario: Celular usa roleta

- **WHEN** usuario abre escolha de horario em 360 px
- **THEN** ve roleta de hora e minuto, sem campo digitavel

### Requirement: Acoes de formulario acima da tab bar

Formulario com acao principal em viewport < 992 px SHALL fixar acoes em barra inferior acima da tab bar, respeitando safe-area.

#### Scenario: Nova consulta em 360

- **WHEN** usuario abre Nova consulta em 360 px
- **THEN** Marcar consulta e Cancelar ficam visiveis inteiros acima da tab bar
