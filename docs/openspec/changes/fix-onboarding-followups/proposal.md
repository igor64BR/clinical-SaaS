# Proposta: ajustes pós-onboarding (PR #88)

## Por quê

Três sobras do PR #88:

1. Aceitar convite logado com outra conta confunde: tela não avisa que sessão atual é de outra pessoa.
2. Front reconhece 409 de conta paciente pelo `title` do ProblemDetails (regex `/patient/`). Frágil: texto muda, quebra.
3. Shell 360 px: nome da organização ("Carvalho - Souza") quebra letra a letra ao lado do seletor de unidade.

## O que muda

1. **Aviso de sessão.** `/aceitar-convite` com sessão ativa mostra `app-alert-banner` (tom aviso): "Você está conectado como {e-mail}. O convite vale para {e-mail mascarado}." Botão "Sair e continuar" encerra a sessão e fica na tela. Aceite segue possível (convite é por token, não por sessão). Fim continua levando ao login.
2. **Código fixo no 409.** Back: todo 409 de convite leva `extensions.code` (convenção já usada em Dentistry/Privacy): `invitation-patient-account`, `invitation-duplicate`, `invitation-not-pending`, `invitation-unit-inactive`, `invitation-accepted`, `invitation-retry`. Front usa `code`, não `title`. Testes back conferem o código; isolamento A x B segue igual.
3. **Header 360.** Nome da org numa linha só, `text-overflow: ellipsis`, `min-width: 0`; nome completo em `title`/aria. Seletor de unidade mantém largura.

## Fora do escopo

Trocar de conta automaticamente. Outros 409 fora de convites. Redesenho do header.

## Riscos

- Mudança no contrato (novo campo opcional): OpenAPI regenerado, cliente front regenerado. Sem quebra.
- E-mail da sessão vem do `/me/context` já carregado; sem chamada nova.
