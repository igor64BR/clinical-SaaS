## 1. Back

- [x] 1.1 `extensions.code` em todo 409 de InvitationEndpoints
- [x] 1.2 Testes de integração conferem `code` (aceite paciente, duplicado, revogar aceito)
- [x] 1.3 OpenAPI sem mudança de schema (`code` é extensão do ProblemDetails)

## 2. Front

- [x] 2.1 auth.service usa `code === 'invitation-patient-account'`
- [x] 2.2 Banner de sessão ativa + "Sair e continuar" em aceitar convite (i18n pt-BR)
- [x] 2.3 Header: nome da org truncado com reticências
- [x] 2.4 Testes vitest (code, banner, logout)

## 3. Evidência

- [ ] 3.1 Prints 360/1280 claro/escuro: aceitar convite logado, header com nome longo
- [ ] 3.2 CI verde, arquivar change
