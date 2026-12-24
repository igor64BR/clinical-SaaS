## 1. Base

- [x] 1.1 Dep `@microsoft/signalr` (host + lock); textos em `pt-BR.json`
- [x] 1.2 Teste RED: `RealtimeService` com hub fake (conecta, reconecta, troca de token, logout para)
- [x] 1.3 `RealtimeService` + signal de estado

## 2. Sino e central

- [x] 2.1 Sino com badge no shell (permissao `notifications.read`)
- [x] 2.2 Central `/notificacoes`: lista paginada, marcar lida, marcar todas, estados
- [x] 2.3 Evento `notification`: badge, lista, toast

## 3. Agenda tempo real

- [x] 3.1 Teste RED: `agendaChanged` da unidade/dia ativo recarrega com debounce; outro dia nao
- [x] 3.2 Agenda e Minha agenda recarregam; recarga ao reconectar; aviso offline

## 4. Back

- [x] 4.1 Teste RED: paciente nao entra no grupo de unidade
- [x] 4.2 Hub so adiciona equipe em `unit:*`

## 5. Fechamento

- [x] 5.1 E2E: agenda atualiza entre sessoes; sino e marcar lida
- [x] 5.2 Prints 360/1280 claro/escuro; acessibilidade; `openspec validate --all --strict`
- [x] 5.3 Arquivar `add-notifications-api` e esta change
