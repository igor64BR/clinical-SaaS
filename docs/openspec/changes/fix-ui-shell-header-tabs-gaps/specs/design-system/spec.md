## MODIFIED Requirements

### Requirement: Controle segmentado

`app-segmented` SHALL ser `radiogroup` de 2 a 4 opcoes exclusivas, setas movem, alvo >= 44 px, estado ativo por cor e peso, nao so cor. Rotulo MUST NOT truncar; quando opcoes nao cabem, grupo SHALL rolar na horizontal.

#### Scenario: Troca de visao

- **GIVEN** Dia selecionado
- **WHEN** usuario aperta seta direita
- **THEN** Semana fica selecionada e `aria-checked=true`

#### Scenario: Quatro opcoes em 360 px

- **GIVEN** Convites em 360 px
- **WHEN** segmentado Pendentes/Aceitos/Expirados/Revogados renderiza
- **THEN** nenhum rotulo trunca e grupo rola na horizontal ate Revogados

### Requirement: Barra inferior

Barra de abas SHALL dar largura igual a cada aba, rotulo com respiro lateral, alvo >= 44 px, safe-area inferior. Rotulo SHALL usar `--app-font-caption` no proprio `ion-label` e MUST NOT truncar com 5 abas em 360 px. Ativo SHALL ter barra de 2 px no topo da aba, cor accent e peso 600. MUST NOT usar caixa de fundo apertada.

#### Scenario: Tres abas

- **GIVEN** 360 px e 3 abas
- **WHEN** shell renderiza
- **THEN** abas medem o mesmo largura e rotulo nao toca a borda

#### Scenario: Cinco abas do admin

- **GIVEN** 360 px e abas Agenda, Pacientes, Financeiro, Unidades, Mais
- **WHEN** shell renderiza
- **THEN** todos os rotulos aparecem inteiros

## ADDED Requirements

### Requirement: Respiro entre blocos de formulario

Blocos irmaos num formulario ou cartao (resumo, linha de campos, texto de ajuda, botao) SHALL ter gap de token do DS (`--app-space-3` ou `--app-space-4`). MUST NOT colar bloco no seguinte.

#### Scenario: Aceitar convite

- **GIVEN** 360 px em aceitar convite
- **WHEN** tela renderiza
- **THEN** resumo do convite e campo "Seu nome completo" separados por `--app-space-4`
