---
name: mobile-first-ui
description: Use when building or reviewing any front-end screen, component or layout in front-end/ (Angular + Ionic + Capacitor). Enforces mobile-first order - smallest viewport first, then progressive enhancement up to desktop - plus touch, safe-area, performance and native-shell rules.
---

# Mobile-first UI

Projeto: clinical-application. Front-end Angular + Ionic + Capacitor. Um codigo para web, Android e iOS.
Regra-mae: tela nasce em 360 px. Desktop e melhoria progressiva, nunca o contrario.

Usar junto com:
- `ux-design-implementation` para heuristicas, vieses e escrita de interface.
- `angular-developer` para padroes Angular.
- `no-ai-slop` para visual sem cara de template de IA.
- `accessibility-audit` antes de fechar a change.

## Ordem de trabalho (obrigatoria)

1. Definir a tarefa principal da tela em uma frase. Tela tem uma acao primaria.
2. Desenhar e implementar em 360x640 (Android pequeno). Conferir em 320 px sem quebra.
3. Testar em 390x844 (iPhone atual) com safe areas.
4. So entao expandir: tablet 768 px, desktop 1024 px e 1440 px.
5. Cada breakpoint adiciona espaco ou colunas. Nao remove funcao que existia no mobile.

## Breakpoints

CSS com `min-width` apenas. Proibido `max-width` para layout base.

| Token | min-width | Uso |
|---|---|---|
| base | 0 | 1 coluna, navegacao por tabs inferiores |
| `sm` | 576px | ajustes finos de espacamento |
| `md` | 768px | 2 colunas, lista + detalhe lado a lado opcional |
| `lg` | 1024px | menu lateral (split-pane Ionic), dashboards em grade |
| `xl` | 1440px | largura maxima de conteudo; nao esticar texto |

Usar os mesmos valores do grid Ionic. Tokens ficam em um unico arquivo de tema.

## Layout e navegacao

- Base: `ion-tabs` com ate 5 destinos no rodape. Acoes frequentes ao alcance do polegar.
- `lg+`: `ion-split-pane` com menu lateral. Mesmas rotas, mesma hierarquia.
- Acao primaria no terco inferior da tela no mobile (zona do polegar). FAB so se for a unica acao primaria.
- Listas longas: `ion-infinite-scroll` ou virtual scroll. Nunca tabela larga no mobile. Tabela vira lista de cards; em `lg+` pode virar tabela.
- Formularios: uma coluna no mobile. Formulario longo vira passos (ver skill `multi-step-form-design`).
- Modais: no mobile usar sheet modal (`ion-modal` com breakpoints). Em `lg+`, dialogo centralizado.
- Voltar sempre previsivel: botao voltar do Android e gesto de swipe do iOS funcionam em toda rota.

## Toque e entrada

- Alvo de toque minimo 44x44 px (WCAG 2.5.8 pede 24 px; projeto adota 44). Espaco de 8 px entre alvos.
- Nenhuma funcao depende de hover. Hover so enfeita.
- `inputmode` e `autocomplete` corretos: CPF `numeric`, telefone `tel`, email `email`, CEP `numeric`.
- Mascaras nao bloqueiam colar texto. Colar CPF com pontos funciona.
- Teclado virtual nao cobre o campo ativo nem o botao de enviar.
- Campos de data e hora usam `ion-datetime` (nativo do Ionic), nao datepicker de desktop.
- Copiar para area de transferencia (ex.: carteirinha de convenio): feedback visual e tatil (Haptics do Capacitor) em ate 100 ms.

## Safe area e shell nativo

- Respeitar `env(safe-area-inset-*)` em header, tab bar e sheets.
- Status bar e splash configurados por plataforma via plugins Capacitor.
- Push: plugin `@capacitor/push-notifications`. Pedir permissao so depois de explicar o beneficio, nunca no primeiro abrir.
- Deep links abrem a rota certa no app e na web (links de convite e de pagamento).
- Offline: tela mostra estado offline claro. Acao de escrita sem rede nao some em silencio.

## Desempenho (orcamento mobile)

Medir em Moto G Power (ou perfil "Slow 4G + 4x CPU" do DevTools):
- LCP < 2,5 s; INP < 200 ms; CLS < 0,1.
- JS inicial < 200 KB gzip. Rotas com lazy loading. Componentes standalone.
- Imagens responsivas (`srcset`), lazy, com dimensoes declaradas.
- Skeleton para carga > 300 ms. Spinner sozinho so para acao curta.

## Tipografia e conteudo

- Corpo minimo 16 px (evita zoom automatico no iOS em inputs).
- Linha de texto maxima de 75 caracteres em telas grandes.
- Respeitar tamanho de fonte do sistema (Dynamic Type / escala do Android) ate 200% sem perder conteudo.
- Tema claro e escuro via `prefers-color-scheme`, contraste AA nos dois.

## Checklist de revisao (fechar change de UI)

- [ ] Implementado primeiro em 360 px; capturas em 360, 390, 768, 1024 e 1440 anexadas na PR.
- [ ] Nenhum `max-width` em media query de layout base.
- [ ] Alvos >= 44 px; nada depende de hover.
- [ ] Safe areas ok no iOS e no Android (emulador ou dispositivo).
- [ ] Orcamento de desempenho medido e registrado.
- [ ] Zoom 200% e fonte do sistema grande sem corte.
- [ ] `accessibility-audit` e `ux-design-implementation` aplicados.
