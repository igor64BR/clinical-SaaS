# public-business-page-ui Specification

## Purpose

Telas do front para a página pública do negócio: a vitrine que o visitante acessa sem login (dados da organização e unidades, com retorno ao fluxo após entrar) e a tela administrativa que gera e compartilha o link público e o QR code.

## Requirements

### Requirement: Pagina publica da organizacao

Rota anonima `/c/:slug` SHALL mostrar nome da org, unidades ativas (endereco, telefone, WhatsApp) e servicos ativos (nome, duracao) do `GET /api/public/organizations/{slug}`. Tela MUST NOT mostrar preco. Tela MUST funcionar em 360 px sem rolagem horizontal. Texto MUST vir do i18n pt-BR.

#### Scenario: Visitante abre slug valido

- **GIVEN** org ativa `clinica-sorriso` com 2 unidades e 3 servicos ativos
- **WHEN** visitante anonimo abre `/c/clinica-sorriso`
- **THEN** ve nome da org, 2 unidades com endereco e 3 servicos com duracao, sem preco

#### Scenario: Contato da unidade

- **GIVEN** unidade com telefone e WhatsApp
- **WHEN** pagina renderiza
- **THEN** telefone e link `tel:` e WhatsApp e link `https://wa.me/55<digitos>` em nova aba

#### Scenario: Unidade sem WhatsApp

- **GIVEN** unidade com `whatsApp` nulo
- **WHEN** pagina renderiza
- **THEN** link de WhatsApp nao aparece

#### Scenario: Slug inexistente

- **GIVEN** slug sem org
- **WHEN** API responde 404
- **THEN** tela amigavel "Clinica nao encontrada", sem detalhe tecnico

#### Scenario: Muitas requisicoes

- **GIVEN** IP acima do limite
- **WHEN** API responde 429
- **THEN** aviso para tentar de novo em instantes

### Requirement: Slug canonico na URL

Front SHALL normalizar slug com trim e minusculas antes de chamar API. URL diferente da forma canonica MUST ser trocada sem nova entrada no historico.

#### Scenario: Slug com maiusculas

- **GIVEN** visitante abre `/c/Clinica-Sorriso`
- **WHEN** pagina carrega
- **THEN** URL vira `/c/clinica-sorriso` com `replaceUrl` e API recebe `clinica-sorriso`

### Requirement: Botao Agendar da pagina publica

Botao Agendar SHALL levar paciente a Nova consulta. Anonimo MUST passar pelo login com `returnUrl=/app/agendar`. Pagina SHALL indicar contato com a clinica para quem ainda nao tem conta.

#### Scenario: Visitante anonimo

- **GIVEN** visitante sem sessao
- **WHEN** toca Agendar
- **THEN** vai para `/entrar?returnUrl=/app/agendar`; apos login cai em Nova consulta

#### Scenario: Paciente logado

- **GIVEN** paciente com sessao
- **WHEN** toca Agendar
- **THEN** vai direto para `/app/agendar`

### Requirement: Link e QR da pagina publica para o admin

Admin com `units.manage` SHALL ver o link publico da propria org, copiar o link e baixar QR code em PNG e SVG gerado no front. Usuario sem `units.manage` MUST NOT acessar a tela.

#### Scenario: Copiar link

- **GIVEN** admin da org `clinica-sorriso`
- **WHEN** abre Pagina publica e toca Copiar
- **THEN** area de transferencia recebe `<origem>/c/clinica-sorriso` e aparece confirmacao

#### Scenario: Baixar QR

- **GIVEN** admin na tela Pagina publica
- **WHEN** toca Baixar PNG ou Baixar SVG
- **THEN** baixa `pagina-publica-clinica-sorriso.png` ou `.svg` com QR do link

#### Scenario: Sem permissao

- **GIVEN** secretaria sem `units.manage`
- **WHEN** abre `/app/unidades/pagina-publica`
- **THEN** guard leva para sem permissao
