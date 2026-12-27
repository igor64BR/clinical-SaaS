## ADDED Requirements

### Requirement: Aviso de sessao ao aceitar convite

`/aceitar-convite` com sessao ativa SHALL avisar e-mail da sessao e oferecer sair e continuar.

#### Scenario: Logado com outra conta

- **WHEN** usuario logado abre link de convite
- **THEN** banner de aviso mostra e-mail da sessao e botao "Sair e continuar"

#### Scenario: Conflito por codigo

- **WHEN** aceite responde 409 com `code = invitation-patient-account`
- **THEN** tela explica que e-mail de paciente nao entra na equipe
