---
name: ux-design-implementation
description: Use when designing, styling, writing copy for or reviewing any user-facing screen in clinical-application. Synthesizes UX research, Nielsen's 10 heuristics, cognitive biases and behavioral psychology, UX writing (pt-BR), accessibility and healthcare-specific trust rules into an implementation workflow for the Angular/Ionic front-end.
---

# UX design para implementacao

Sintese propria do projeto. Fontes compostas: `ux-research`, `usability-testing`, `journey-mapping`,
`information-architecture`, `form-strategy`, `multi-step-form-design`, `scheduler-and-booking-design`,
`design-system`, `accessibility-audit`, `no-ai-slop`, `humanizer`. Ordem de viewport: `mobile-first-ui`.

Contexto: sistema de saude. Usuarios vao de paciente idoso com celular simples a dentista entre atendimentos.
Erro aqui custa consulta perdida, cobranca errada ou dado sensivel exposto. Clareza vence estetica.

## Fluxo por tela ou fluxo novo

1. **Pergunta de pesquisa.** Qual decisao a tela habilita? Para quem (papel)? Registrar em `design.md` da change.
2. **Evidencia.** Usar achados em `docs/ux/` (pesquisa, personas, jornadas). Sem evidencia: declarar hipotese, nunca inventar dado (regra de dado indisponivel do `ux-research`).
3. **Jornada.** Situar a tela na jornada do papel (`journey-mapping`). Estado anterior e proximo passo explicitos.
4. **Rascunho de baixa fidelidade** em 360 px (wireframe ou componente cru). Nada de prototipo HTML/CSS vanilla no repo.
5. **Passada de heuristicas** (tabela abaixo). Registrar violacoes e correcao.
6. **Passada de vieses e etica** (tabela abaixo).
7. **Escrita de interface** (regras abaixo), revisada com `humanizer`.
8. **Visual** com tokens do design system; revisar com `no-ai-slop`.
9. **Acessibilidade** WCAG 2.2 AA (`accessibility-audit`).
10. **Teste de usabilidade** rapido: 3 a 5 pessoas do papel-alvo, tarefa principal, sucesso e tempo (`usability-testing`). Registrar em `docs/ux/testes/`.
11. **grill-me** com o usuario antes de fechar.

## Heuristicas de Nielsen aplicadas ao produto

| # | Heuristica | Regra concreta aqui |
|---|---|---|
| 1 | Visibilidade do estado | Status da consulta sempre visivel (agendada, confirmada, paga, realizada, cancelada, falta). Pagamento Pix mostra contagem e confirma sozinho. Sync de calendario mostra ultima sincronizacao. |
| 2 | Correspondencia com o mundo real | Linguagem do paciente: "consulta", "dentista", "plano de saude/convenio". Termo tecnico so para clinico (ex.: notacao FDI no odontograma). |
| 3 | Controle e liberdade | Cancelar e remarcar a 2 toques do detalhe da consulta. Desfazer para acao reversivel. Rascunho salvo em formulario longo. |
| 4 | Consistencia e padroes | Componentes Ionic e padrao de plataforma. Mesma acao, mesmo nome, mesmo lugar em todos os papeis. |
| 5 | Prevencao de erro | Bloquear horario indisponivel em vez de avisar depois. Confirmar acao destrutiva ou com dinheiro mostrando a consequencia ("Estorno de R$ 150,00 no cartao final 1234"). Validacao em linha ao sair do campo. |
| 6 | Reconhecer em vez de lembrar | Mostrar ultimo servico, clinico e unidade usados. Convenio e forma de pagamento pre-selecionados. |
| 7 | Flexibilidade e eficiencia | Secretario: busca de paciente por nome, CPF ou telefone em um campo; atalhos de teclado em `lg+`. Paciente: "agendar de novo". |
| 8 | Estetica minimalista | Uma acao primaria por tela. Dashboard mostra 3 a 5 indicadores-chave; detalhe sob demanda. |
| 9 | Recuperar de erros | Mensagem diz o que houve, por que e o que fazer. Pagamento recusado oferece outro meio sem perder o agendamento reservado. |
| 10 | Ajuda e documentacao | Ajuda contextual curta (tooltip/sheet) em telas complexas: odontograma, politica de estorno, integracao de calendario. |

## Psicologia, vieses e etica

Usar vieses para reduzir atrito. Nunca para manipular. Dark pattern e proibido (saude e dinheiro).

| Principio | Uso permitido | Proibido |
|---|---|---|
| Lei de Hick | Poucas opcoes por passo; servicos agrupados por categoria | Esconder opcao para forcar escolha |
| Lei de Fitts | Acao primaria grande, perto do polegar | Botao de cancelar minusculo |
| Carga cognitiva / Miller | Formularios em blocos de 3 a 5 campos | Formulario unico gigante no mobile |
| Efeito de ancoragem | Mostrar preco total e cobertura antes de confirmar | Preco parcial que cresce no fim (drip pricing) |
| Default / status quo | Lembrete de consulta ativo por padrao; e-mail formal obrigatorio | Opt-in de marketing pre-marcado |
| Aversao a perda | Avisar prazo de cancelamento com estorno integral | Contagem falsa de urgencia |
| Prova social | Nao usar no MVP (contexto clinico) | Avaliacao falsa |
| Efeito Zeigarnik | Indicador de progresso em cadastro e anamnese | Barra de progresso que mente |
| Peak-end | Tela final do agendamento clara: data, local, como chegar, adicionar ao calendario | Fim com upsell |
| Viés de confirmacao (time) | Testar com usuario real antes de dar por certo | Validar so com equipe |

Ansiedade em saude: tom calmo, sem alarme, sem emoji em contexto clinico. Dado sensivel nunca aparece em notificacao push ou previa de WhatsApp (ex.: "Voce tem uma atualizacao", nao o procedimento).

## Escrita de interface (pt-BR)

- Voz: direta, respeitosa, "voce". Sem jargao de TI nem de IA ("Ops!", "Algo deu errado :(" proibidos).
- Botao diz a acao e o objeto: "Confirmar consulta", "Pagar R$ 150,00", nunca "OK" ou "Enviar".
- Erro: o que houve + o que fazer. Ex.: "Cartao recusado pelo banco. Tente outro cartao ou pague com Pix."
- Estado vazio ensina o proximo passo. Ex.: "Nenhuma consulta marcada. Agendar consulta".
- Datas por extenso curto: "ter., 12 de jan., 14:30". Fuso da unidade explicito quando diferir do aparelho.
- Dinheiro sempre `R$ 1.234,56`. Nunca abreviar valor de cobranca.
- Strings externalizadas (i18n), nada hardcoded em template.
- Revisar todo texto com `humanizer`.

## Visual (anti-slop)

- Seguir `no-ai-slop`: sem gradiente roxo generico, sem cards com sombra em tudo, sem emoji decorativo, sem "hero" de landing dentro do app.
- Paleta de saude sobria; cor de status com icone e texto (nunca so cor).
- Densidade: confortavel para paciente, compacta opcional para secretario em `lg+`.
- Tokens unicos (cor, espaco, raio, tipografia) no design system. Componente novo so se o Ionic nao resolver.

## Padroes especificos do dominio

- **Agendamento** (`scheduler-and-booking-design`): servico, profissional, unidade, data, horario, pagamento, confirmacao. Mostrar so horarios realmente livres. Reservar o horario durante o pagamento com prazo visivel.
- **Carteirinha de convenio**: visual de cartao; cada campo com botao copiar, feedback "Copiado" e haptic. Leitor de tela anuncia o campo copiado.
- **Odontograma**: notacao FDI, alternancia permanente/decidua, legenda fixa, zoom por toque, alternativa em lista para acessibilidade.
- **Dashboards**: periodo e filtros no topo e persistentes; numero grande + variacao vs periodo anterior; grafico com tabela alternativa acessivel.
- **Dado clinico**: indicar visualmente quem pode ver (ex.: "Visivel so para clinicos desta unidade").

## Checklist de saida

- [ ] Pergunta de pesquisa e evidencia (ou hipotese declarada) no `design.md`.
- [ ] 10 heuristicas revisadas; violacoes resolvidas ou justificadas.
- [ ] Nenhum dark pattern; vieses usados listados.
- [ ] Textos revisados com `humanizer`; strings externalizadas.
- [ ] `no-ai-slop` e `accessibility-audit` aplicados.
- [ ] Teste rapido com 3 a 5 usuarios registrado ou pendencia declarada.
- [ ] Checklist do `mobile-first-ui` completo.
