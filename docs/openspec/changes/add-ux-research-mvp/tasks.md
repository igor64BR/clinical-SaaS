## 1. Decisoes e limpeza

- [x] 1.1 D-60 a D-79 no registro de decisoes
- [x] 1.2 `docs/handoffs/` movido para fora do repo

## 2. Pesquisa

- [x] 2.1 `docs/ux/personas.md`: 5 proto-personas, hipoteses `[H]`
- [x] 2.2 `docs/ux/jornadas.md`: UC-01, UC-02, UC-03, UC-05, UC-08

## 3. Estrutura e prototipo

- [x] 3.1 `docs/ux/arquitetura-informacao.md`: destinos por papel, tabs x split-pane
- [x] 3.2 `docs/ux/wireframes.md`: telas das 5 jornadas em 360 px + variante desktop do shell
- [x] 3.3 `docs/ux/design-system.md`: tokens, tema, tabela de contraste
- [x] 3.4 Wireframe: 30 telas mobile + 12 desktop aprovadas (D-72)
- [x] 3.5 Wireframe completo (D-73): todo RF Deve e Pode, UC-01 a UC-11, mobile e desktop, 4 telas em tema escuro
- [x] 3.6 `docs/ux/cobertura-requisitos.md`: matriz RF, UC e RN; mapa mobile para desktop
- [x] 3.7 `docs/ux/wireframes.md` e `docs/ux/arquitetura-informacao.md`: entrada por tela nova e destinos por papel completos
- [x] 3.9 Rodada D-74 a D-79: Facebook no login social, pagar na clinica (RF-PAG-16), contatos rapidos (RF-ORG-09, RF-PAC-18, RF-IAM-16), servicos com materiais e desabilitar (RF-CAT-07, RF-CAT-08), pagamento recusado com alternativas
- [x] 3.10 Desenho dividido em 6 arquivos por perfil, `mvp.excalidraw` removido (D-78); `check_coverage.py` le todos e exige cada ID em um unico arquivo
- [x] 3.8 Verificacao visual de todo frame (render + inspecao) e lint geometrico do gerador sem aviso

## 4. Entrega

- [x] 4.1 Teste do doc: todo ID `W-*` citado em jornada existe em wireframe; contraste recalculado por script
- [x] 4.1b `python3 docs/wireframes/check_coverage.py`: todo RF Deve/Pode na matriz, todo ID citado e frame, todo mobile com desktop
- [x] 4.2 `npm run spec:validate` e `npm run format:check` ok
- [ ] 4.3 Gate 2 com Igor (aprovar wireframe e paleta); PR; CI verde; merge; arquivar
