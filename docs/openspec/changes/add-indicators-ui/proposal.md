# Proposta: tela de indicadores (RF-IND-01..03, RF-IND-06, RF-IND-10)

## Por que

API `GET /api/indicators` e preferencias prontas (PR #98). Menu ainda mostra placeholder em Painel, Indicadores e Meus indicadores. Secretario, clinico e admin nao veem metrica nenhuma.

## O que muda

1. **Destino unico `indicadores`** (rotulo "Indicadores", permissao `indicators.read`) substitui `painel`, `indicadores-operacionais` e `meus-indicadores`. API ja escopa por papel (RF-IND-10); tres destinos duplicariam o mesmo dado para multipapel.
2. **Tela `/app/indicadores`** (wireframes W-IND-01/02/03/07, D-IND-01): periodo (semana, mes, trimestre, semestre, ano, livre), filtros clinico e servico, cards de metrica com valor e variacao contra periodo anterior, grafico de barras atual x anterior e tabela equivalente acessivel (RF-IND-06).
3. **360:** filtros em sheet (`ion-modal` com breakpoints); grafico e tabela alternam por `app-segmented`. **lg:** filtros em linha; grafico e tabela lado a lado.
4. **Filtro salvo** (RF-IND-02): abre com `GET /api/indicators/preferences`; aplicar filtro grava com `PUT`.
5. **Papel:** metrica `null` (receita/ticket para secretario) nao aparece. Periodo `suppressed` mostra "Dados insuficientes" (RF-IND-05), nunca zero.

## Fora do escopo

Exportacao (RF-IND-07), super admin (RF-IND-08), indicador clinico/plano (RF-IND-09), soma de unidades. Back sem mudanca.

## Riscos

- Grafico sem biblioteca: barras em CSS. Menos recurso, zero dependencia nova. Aceito.
