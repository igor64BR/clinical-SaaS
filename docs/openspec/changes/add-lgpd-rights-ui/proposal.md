## Why

D-96 change 4 de 4. `add-lgpd-rights-api` (#78) entregou vinculo conta-paciente, aceite versionado, pedidos do titular, exportacao JSON cifrada, eliminacao pelo admin e log de acessos em `/api/me/privacy/*`, `/api/privacy-requests` e `/api/patients/{id}/*`. Sem tela, nada disso chega ao titular nem a equipe. Cliente TS ja gerado.

## What Changes

- **Area do paciente minima:** destino `perfil` (perfil `patient`) passa a `built` com a secao "Privacidade e dados". `agendar` e `minhas-consultas` seguem nao construidos. Home do paciente = `perfil`.
- **Aceite bloqueante (RNF-LGPD-02):** guard em todo `/app` para conta paciente le `GET /api/me/privacy`; com `consentRequired=true` redireciona para `/app/aceite` (fora do shell, sem navegacao). Tela mostra versao vigente de Termos de uso e Politica de privacidade (link para o texto), duas caixas obrigatorias, botao "Aceitar e continuar" (`POST consents`, canal `app`). Sair da conta disponivel. Sem aceite, nenhuma outra rota abre.
- **Meus pedidos (RF-PAC-11/12, UC-11):** lista em cards (regra DS #77): tipo, status (badge), aberto em, prazo (15 dias), resposta. Acoes "Exportar meus dados", "Pedir correcao" (texto obrigatorio, min 10), "Pedir eliminacao" (dialogo explicando o que e apagado e o que fica guardado: prontuario 20 anos, pagamentos fiscais). Pedido aberto do mesmo tipo desabilita o botao.
- **Download da exportacao:** pedido `export` concluido mostra "Baixar (JSON)" e validade (7 dias). Download via blob (`GET exports/{id}`), nome `meus-dados-<data>.json`. Expirado: texto "Arquivo expirado, peca de novo".
- **Quem acessou meus dados:** lista paginada em cards (rolagem infinita): quando (pt-BR), unidade, papel, nome do profissional, tipo (leitura/escrita, prontuario/cadastro). Nunca conteudo clinico.
- **Fila de pedidos (secretario/admin, `privacy-requests.manage`):** destino novo `pedidos-lgpd` (icone `shield-check`, perfis secretary/admin, fora das abas 360, no menu "Mais"). Filtro segmentado Abertos/Concluidos/Recusados, cards com paciente, tipo, aberto em, prazo com destaque quando vencendo (<= 3 dias) ou vencido. Detalhe: concluir com resposta, recusar com motivo (min 10). Exportacao: equipe so ve status, nunca conteudo.
- **Eliminacao pelo admin (`privacy.erase`):** no detalhe de pedido `erasure`, botao destrutivo "Anonimizar titular" so para admin. Dialogo (bottom sheet 360, modal 1280) lista consequencias, exige digitar o nome do paciente para habilitar, envia `confirm=true`. Irreversivel. Secretario ve o pedido mas sem o botao.
- **Vinculo da conta na ficha:** ficha do paciente (secretario/admin) ganha bloco "Conta do paciente": vinculada (e-mail) ou "Vincular conta" (`POST account-link`; 404/409 com mensagem no lugar). Tambem "Registrar pedido no balcao" (`POST /api/patients/{id}/privacy-requests`).
- Estados em toda tela: skeleton, vazio, erro com tentar de novo; 403 -> "sem permissao". Texto so em `pt-BR.json`.
- Testes: Vitest (guard de aceite, botoes desabilitados com pedido aberto, prazo vencendo, confirmacao por nome, permissoes secretario x admin, download blob) e E2E Playwright: `paciente@` aceita termos, pede exportacao, secretario conclui, paciente baixa; paciente pede eliminacao, admin anonimiza; secretario nao ve botao de anonimizar; clinico recebe "sem permissao" em `/app/pedidos-lgpd`. Prints 360/1280 claro/escuro.

## Decisoes do Gate 1 (aprovadas)

1. Construir so a secao Privacidade dentro de `perfil`; agendar/minhas consultas do paciente ficam para change propria.
2. Aceite como rota fora do shell + guard (bloqueio real, nao modal fechavel).
3. Texto de Termos e Politica: placeholder versionado em `assets/legal/` marcado "minuta" ate docs/juridico P-02; versao vem da API.
4. Confirmacao da eliminacao por digitacao do nome (alem de `confirm=true`).
5. Fila como destino proprio `pedidos-lgpd` no menu "Mais", nao aba.
6. Sem mudanca de API. Lacuna achada vira card.

## Fora desta change

PDF da exportacao, convite/QR, agendamento pelo paciente, textos juridicos finais, notificacao de pedido vencendo.

## Capabilities

### New Capabilities

- `patient-privacy-ui`: telas LGPD do titular e da equipe.

## Impact

RF-PAC-11, RF-PAC-12, RN-20, RN-37, RNF-LGPD-02, UC-11. D-29, D-44, D-96. So front-end. Depende de #78 (em main).

## Evidencia do Gate 1

- 2026-12-25: Gate 1 aprovado pelo supervisor por delegacao do Igor. Decisoes acima aceitas sem ajustes (aceite como rota fora do shell, protegida por guard de consentRequired).
