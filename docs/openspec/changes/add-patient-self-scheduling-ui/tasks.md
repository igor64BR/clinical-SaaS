# Tarefas

- [ ] 1. Servico front `patient-scheduling` sobre cliente gerado (`/me/appointments`, `/me/availability`, cancel, reschedule) + `unit-policy` (GET/PUT). Testes Vitest.
- [ ] 2. Pagina Minhas consultas + rota/guard de paciente + item de menu. Estados vazio, erro, 403 sem cadastro.
- [ ] 3. Fluxo Nova consulta (servico, unidade, clinico, horario) com revisao; trata 409.
- [ ] 4. Cancelar e remarcar; trata 422 `self-service-notice` com aviso e contato.
- [ ] 5. Tela Politica de agenda da unidade (admin), validacao 0-168.
- [ ] 6. i18n pt-BR (Transloco), revisao humanizer.
- [ ] 7. Testes unitarios + e2e Playwright do fluxo do paciente (seed paciente@test.com) e da politica (admin@test.com).
- [ ] 8. Evidencia: prints 360 e 1280, claro e escuro. lint, test, build verdes.
