## 1. Base

- [ ] 1.1 Servico `privacy.service.ts` sobre o cliente gerado (me, requests, exports blob, access-log, fila, resolve/reject, erase, account-link)
- [ ] 1.2 Destinos `perfil` (built, home do paciente) e `pedidos-lgpd` (secretary/admin, `privacy-requests.manage`)
- [ ] 1.3 i18n pt-BR

## 2. Titular

- [ ] 2.1 Guard de aceite + rota `/app/aceite` fora do shell
- [ ] 2.2 Perfil > Privacidade: meus pedidos em cards, abrir export/correcao/eliminacao
- [ ] 2.3 Download da exportacao (blob, validade, expirado)
- [ ] 2.4 Quem acessou meus dados (paginado, cards)

## 3. Equipe

- [ ] 3.1 Fila `pedidos-lgpd` com filtro e prazo vencendo
- [ ] 3.2 Detalhe: concluir/recusar
- [ ] 3.3 Anonimizar (so admin) com confirmacao por nome
- [ ] 3.4 Ficha: bloco Conta do paciente (vincular) + registrar pedido no balcao

## 4. Evidencia

- [ ] 4.1 Vitest
- [ ] 4.2 E2E Playwright
- [ ] 4.3 Prints 360/1280 claro/escuro
- [ ] 4.4 openspec validate --strict
