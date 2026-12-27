# auth-onboarding-ui Specification

## Purpose

Telas de conta fora do login e de convites: esqueci senha, redefinir senha, aceitar convite e gestao de convites pelo admin. Mobile-first 360.

## Requirements

### Requirement: Tela Esqueci minha senha

Login SHALL ter link "Esqueci minha senha" para `/esqueci-senha`. Tela pede e-mail. Resposta sempre neutra (mesma mensagem com ou sem conta). 429 pede espera.

#### Scenario: Pedido enviado

- **WHEN** usuario informa e-mail valido e envia
- **THEN** tela mostra "Confira seu e-mail" sem dizer se conta existe

#### Scenario: Muitos pedidos

- **WHEN** API responde 429
- **THEN** tela pede para esperar alguns minutos

### Requirement: Tela Redefinir senha

`/redefinir-senha?token=` SHALL pedir nova senha (minimo 10, repetir igual). 204 leva ao login. 400 generico mostra link invalido/expirado com botao "Pedir novo link". 400 em `newPassword` marca o campo. Senha limpa do formulario apos envio.

#### Scenario: Link invalido

- **WHEN** token falta ou API responde 400 sem erro de campo
- **THEN** tela mostra link invalido e oferece pedir novo

#### Scenario: Senha fraca

- **WHEN** API responde 400 com erro em `newPassword`
- **THEN** campo senha mostra erro e formulario continua

### Requirement: Tela Aceitar convite

`/aceitar-convite?token=` SHALL mostrar clinica, unidade, papel e e-mail mascarado. Sem conta: pede nome e senha. Com conta: so confirma. Fim leva ao login. 404 mostra convite invalido. 409 de conta paciente explica e nao repete.

#### Scenario: Conta nova

- **WHEN** previa diz `accountExists=false` e usuario preenche nome e senha
- **THEN** aceite envia nome e senha e tela diz conta criada

#### Scenario: Conta paciente

- **WHEN** aceite responde 409 de conta paciente
- **THEN** tela explica que e-mail de paciente nao entra na equipe

### Requirement: Tela Convites

Admin com `invitations.manage` SHALL ver "Convites" no menu Mais (`/app/convites`). Lista em cards (padrao Pedidos LGPD): segmentado Pendentes/Aceitos/Expirados/Revogados, badge de status, chevron. "Convidar" abre form (e-mail, papel, unidade ativa). Detalhe de pendente tem Reenviar e Revogar (revogar pede confirmacao).

#### Scenario: Sem permissao

- **WHEN** usuario sem `invitations.manage` abre `/app/convites`
- **THEN** destino some do menu e rota cai em sem permissao

#### Scenario: Duplicado

- **WHEN** criar responde 409
- **THEN** form explica que ja existe papel ou convite pendente

#### Scenario: Revogar

- **WHEN** admin confirma revogar convite pendente
- **THEN** status vira Revogado e acoes somem

### Requirement: Aviso de sessao ao aceitar convite

`/aceitar-convite` com sessao ativa SHALL avisar e-mail da sessao e oferecer sair e continuar.

#### Scenario: Logado com outra conta

- **WHEN** usuario logado abre link de convite
- **THEN** banner de aviso mostra e-mail da sessao e botao "Sair e continuar"

#### Scenario: Conflito por codigo

- **WHEN** aceite responde 409 com `code = invitation-patient-account`
- **THEN** tela explica que e-mail de paciente nao entra na equipe
