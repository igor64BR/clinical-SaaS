## MODIFIED Requirements

### Requirement: Exportacao gerada pelo sistema

Exportacao SHALL ser JSON com cadastro, convenios, consultas, pagamentos e prontuario integral, montada pelo sistema sem leitura humana nao clinica. Titular SHALL poder baixar o mesmo conteudo como PDF legivel em pt-BR (`format=pdf`), gerado no download a partir do arquivo cifrado, sem persistir copia. Arquivo SHALL ficar cifrado e expirar em 7 dias. Download SHALL ser so do titular (ou responsavel legal). Equipe MUST NOT baixar conteudo. Pedido e download auditados.

#### Scenario: Secretario tenta baixar

- **GIVEN** exportacao pronta do paciente P
- **WHEN** secretario pede o arquivo
- **THEN** 403 e nenhum dado

#### Scenario: Titular baixa exportacao

- **GIVEN** exportacao pronta
- **WHEN** titular baixa
- **THEN** recebe JSON com prontuario integral e download auditado

#### Scenario: Titular baixa exportacao em PDF

- **GIVEN** exportacao pronta
- **WHEN** titular baixa com `format=pdf`
- **THEN** recebe `application/pdf` em pt-BR com o mesmo conteudo do JSON, incluindo prontuario, e download auditado

#### Scenario: Formato invalido

- **WHEN** titular pede `format` diferente de `json` ou `pdf`
- **THEN** 400 e nada e baixado

#### Scenario: PDF isolado

- **GIVEN** exportacao do titular P na org A
- **WHEN** outro titular da org A ou titular da org B pede o PDF
- **THEN** 404
