## ADDED Requirements

### Requirement: Roda de horario

`app-time-wheel` SHALL mostrar duas colunas (hora, minuto) com `scroll-snap`, item >= 44 px, 3 linhas visiveis. Cada coluna SHALL ser `role=listbox` com `role=option` e `aria-selected`. Setas cima/baixo, Home, End, PageUp e PageDown MUST mover a seleção. Componente MUST receber so horarios livres, MUST listar so horas com algum minuto livre e, para a hora escolhida, so os minutos livres. Horario indisponivel MUST NOT existir na roda, logo MUST NOT ser emitido.

#### Scenario: Teclado so passa por livres

- **GIVEN** livres 09:00 e 09:30, 09:15 ocupado, foco no minuto 00
- **WHEN** usuario aperta seta para baixo
- **THEN** seleção vai a 30, nunca a 15

### Requirement: Controle segmentado

`app-segmented` SHALL ser `radiogroup` de 2 a 4 opcoes exclusivas, setas movem, alvo >= 44 px, estado ativo por cor e peso, nao so cor.

#### Scenario: Troca de visao

- **GIVEN** Dia selecionado
- **WHEN** usuario aperta seta direita
- **THEN** Semana fica selecionada e `aria-checked=true`

### Requirement: Select e checkbox do DS

Formulario MUST NOT usar `select` ou `input type=checkbox` nativo. `ion-select` em `app-field` e `ion-checkbox` SHALL usar tokens do DS, rotulo visivel, alvo >= 44 px e foco visivel.

#### Scenario: Servico

- **GIVEN** Nova consulta aberta
- **WHEN** usuario toca em Serviço
- **THEN** lista DS abre com serviços da unidade

### Requirement: Barra de acao fixa

`app-action-bar` SHALL ficar fixa no rodape da tela acima da barra de abas, com safe-area e botoes >= 44 px. Acao destrutiva MUST NOT ser a primaria.

#### Scenario: Consulta no 360

- **GIVEN** viewport 360 px
- **WHEN** consulta abre
- **THEN** barra de acao visivel sem rolar, acima da barra de abas

### Requirement: Barra inferior

Barra de abas SHALL dar largura igual a cada aba, rotulo com respiro lateral, alvo >= 44 px, safe-area inferior. Ativo SHALL ter barra de 2 px no topo da aba, cor accent e peso 600. MUST NOT usar caixa de fundo apertada.

#### Scenario: Tres abas

- **GIVEN** 360 px e 3 abas
- **WHEN** shell renderiza
- **THEN** abas medem o mesmo largura e rotulo nao toca a borda

### Requirement: Respiro de botao e pagina

Botao com icone e rotulo SHALL usar `--app-button-icon-gap`. Cabecalho de pagina em >= 992 px SHALL ter `padding-top` de `--app-space-6`.

#### Scenario: Expediente

- **GIVEN** desktop 1280 px
- **WHEN** Minha agenda renderiza
- **THEN** icone e texto de Expediente separados por 8 px

## MODIFIED Requirements

### Requirement: Seletor de data e hora

`app-date-time-picker` SHALL mostrar calendario mensal e, quando nao for `dateOnly`, grade de horarios 24 h com numero tabular. Data SHALL aparecer como dd/mm/aaaa. Horario SHALL ter estados livre, ocupado, selecionado e bloqueado, nunca so por cor. Calendario SHALL navegar por teclado (setas, Home/End, PageUp/PageDown). No toque SHALL abrir em folha; no desktop, em popover.

#### Scenario: Horario ocupado

- **GIVEN** horario 14:00 ocupado
- **WHEN** grade renderiza
- **THEN** 14:00 aparece desativado, com texto "ocupado" acessivel, e nao pode ser escolhido

#### Scenario: Data brasileira

- **GIVEN** data 2027-10-28 e `dateOnly`
- **WHEN** campo renderiza
- **THEN** mostra 28/10/2027
