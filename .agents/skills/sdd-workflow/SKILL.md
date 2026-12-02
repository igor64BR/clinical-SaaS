---
name: sdd-workflow
description: Use when starting, implementing, validating or closing any feature, fix or refactor in clinical-application. Defines the project's spec-driven flow on top of OpenSpec (docs/openspec) with grill-me gates, caveman-voice specs and requirement traceability.
---

# Fluxo SDD do projeto

OpenSpec e o motor. Esta skill define o processo. Specs em voz caveman (skill `caveman`). Conversa com o usuario em linguagem natural.

CLI: rodar sempre de dentro de `docs/` (raiz OpenSpec = `docs/openspec`).
Versao fixada em `package.json` da raiz: `npm ci` uma vez, depois `npm run spec -- <cmd>`.

## Ciclo de uma change

1. **Origem.** Pegar IDs em `docs/requisitos/requisitos-mvp.md` (RF/RNF/RN). Sem ID: criar requisito primeiro (com grill-me) e so depois a change.
2. **Explorar.** Duvida de escopo: `openspec-explore`. Lacuna de decisao: `grill-me` com o usuario. Decisao nova vira arquivo em `docs/decisoes/`.
3. **Propor.** `openspec-propose` (ou `openspec-new-change` + `openspec-continue-change`). Nome kebab-case com verbo: `add-agendamento-paciente`.
4. **Gate 1 - grill-me da proposta.** Usuario valida proposal, specs e tasks antes de codigo.
5. **Implementar.** `openspec-apply-change`. TDD (`solid`), clean code (`martin-clean-code`), UI (`mobile-first-ui`, `ux-design-implementation`).
6. **Verificar.** `openspec-verify-change`, testes, lint e build locais e no container.
7. **Gate 2 - grill-me da entrega.** Obrigatorio para toda implementacao (regra do repo). Mostrar evidencia real: testes, capturas, comandos.
8. **PR.** 1 change = 1 branch = 1 PR curta para `main`. Conventional Commits. CI verde.
9. **Arquivar.** Apos merge: `openspec-archive-change` (sincroniza `docs/openspec/specs`). Atualizar status do RF na matriz de rastreabilidade.

## Regras

- Nao escrever codigo sem change aprovada no Gate 1.
- Nao fechar change sem Gate 2.
- Requirement em spec sempre com cenario GIVEN/WHEN/THEN, incluindo papel e isolamento de tenant quando houver dado.
- Change pequena: cabe em PR revisavel (< ~1500 linhas liquidas, fora gerado; acima disso quebra em back e tela, D-96).
- Divergencia entre spec e codigo: spec vence ou e atualizada via nova change. Nunca editar spec arquivada a mao.
