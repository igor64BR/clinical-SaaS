## 1. Base

- [ ] 1.1 Dep `@microsoft/signalr` (host + lock); textos em `pt-BR.json`
- [ ] 1.2 Teste RED: `RealtimeService` com hub fake (conecta, reconecta, troca de token, logout para)
- [ ] 1.3 `RealtimeService` + signal de estado

## 2. Sino e central

- [ ] 2.1 Sino com badge no shell (permissao `notifications.read`)
- [ ] 2.2 Central `/notificacoes`: lista paginada, marcar lida, marcar todas, estados
- [ ] 2.3 Evento `notification`: badge, lista, toast

## 3. Agenda tempo real

- [ ] 3.1 Teste RED: `agendaChanged` da unidade/dia ativo recarrega com debounce; outro dia nao
- [ ] 3.2 Agenda e Minha agenda recarregam; recarga ao reconectar; aviso offline

## 4. Back

- [ ] 4.1 Teste RED: paciente nao entra no grupo de unidade
- [ ] 4.2 Hub so adiciona equipe em `unit:*`

## 5. Fechamento

- [ ] 5.1 E2E: agenda atualiza entre sessoes; sino e marcar lida
- [ ] 5.2 Prints 360/1280 claro/escuro; acessibilidade; `openspec validate --all --strict`
- [ ] 5.3 Arquivar `add-notifications-api` e esta change
