## 1. Base

- [x] 1.1 Servico `privacy.service.ts` sobre o cliente gerado (me, requests, exports blob, access-log, fila, resolve/reject, erase, account-link)
- [x] 1.2 Destinos `perfil` (built, home do paciente) e `pedidos-lgpd` (secretary/admin, `privacy-requests.manage`)
- [x] 1.3 i18n pt-BR

## 2. Titular

- [x] 2.1 Guard de aceite + rota `/app/aceite` fora do shell
- [x] 2.2 Perfil > Privacidade: meus pedidos em cards, abrir export/correcao/eliminacao
- [x] 2.3 Download da exportacao (blob, validade, expirado)
- [x] 2.4 Quem acessou meus dados (paginado, cards)

## 3. Equipe

- [x] 3.1 Fila `pedidos-lgpd` com filtro e prazo vencendo
- [x] 3.2 Detalhe: concluir/recusar
- [x] 3.3 Anonimizar (so admin) com confirmacao por nome
- [x] 3.4 Ficha: acesso ao app (convite/desvinculo do PR #82) + registrar pedido no balcao

## 4. Evidencia

- [x] 4.1 Vitest
- [x] 4.2 E2E Playwright
- [x] 4.3 Prints 360/1280 claro/escuro
- [x] 4.4 openspec validate --strict

## Achados

- API fecha pedido `export` na hora (`response=export_ready`, arquivo 7 dias). Equipe nunca ve export aberto; titular baixa direto. UI traduz o codigo e mostra "Arquivo pronto".
- Dev seed: pedido de correcao do `paciente@` nasce vencido; print da fila move prazos na resposta (API fixa 15 dias).
- Merge de main (PR #82) trocou o vinculo direto por convite com confirmacao do titular. O bloco da ficha desta change ficou so com o pedido no balcao; vinculo/desvinculo usam a secao "Acesso ao app" do main.
