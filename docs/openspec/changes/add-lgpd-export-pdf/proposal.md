## Why

RF-PAC-11 pede exportacao legivel pelo titular. A change `add-lgpd-rights-api` entregou so JSON (decisao 3 do Gate 1); o PDF dependia de escolher lib.

## What Changes

- `GET /api/me/privacy/exports/{id}?format=pdf` devolve o mesmo conteudo do JSON como PDF pt-BR (`application/pdf`). `format` aceita `json` (padrao) ou `pdf`; outro valor = 400.
- PDF montado no download a partir do arquivo cifrado ja guardado: nada novo e persistido; mesma expiracao (410), mesmo dono (so titular/responsavel), mesma auditoria do download.
- Conteudo = o do JSON: cadastro, consentimentos, pedidos e secoes dos modulos (prontuario integral, consultas, pagamentos, odontologia). Prontuario entra porque o JSON atual ja o inclui (spec vigente: "prontuario integral").
- Lib: PDFsharp-MigraDoc **6.2.4 fixada** (ultima versao MIT; 6.5+ virou AGPL/comercial). Fonte Liberation Sans (SIL OFL) embutida no assembly, sem depender de fontes do container.
- Teste: PdfPig (Apache-2.0) so no projeto de testes, para extrair texto do PDF.

## Fora desta change

Botao de baixar PDF nas telas (change `add-lgpd-rights-ui`); layout rico (tabelas, logotipo da clinica).

## Decisoes do Gate 1 (aprovadas pelo supervisor, delegacao do Igor, 2026-12-25)

1. Lib PDFsharp/MigraDoc MIT (rejeitadas: QuestPDF por limite de receita da licenca Community; Chromium por imagem pesada e superficie de ataque). Descoberto na implementacao: so a 6.2.4 e MIT, por isso o pin exato.
2. Renderizar no download, nao guardar segundo arquivo.
3. Prontuario incluso porque o JSON ja inclui.

## Capabilities

- `patient-privacy`: exportacao ganha formato PDF.
