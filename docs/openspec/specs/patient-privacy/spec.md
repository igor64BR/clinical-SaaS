# patient-privacy Specification

## Purpose

Direitos do titular (LGPD art. 18): vinculo conta-paciente, aceite versionado, pedidos, exportacao cifrada, anonimizacao com guarda do prontuario e registro de acessos visivel ao titular.

## Requirements

### Requirement: Vinculo conta-paciente

Secretario ou admin SHALL vincular a ficha a conta cujo e-mail verificado e igual ao e-mail da ficha. E-mail diferente MUST dar 409. Vinculo SHALL ser auditado. Ficha de outra org MUST dar 404.

#### Scenario: Vinculo com e-mail igual

- **GIVEN** ficha com e-mail X e conta com e-mail X
- **WHEN** secretario vincula
- **THEN** ficha guarda a conta e evento de alteracao e gravado

#### Scenario: Vinculo isolado por org

- **GIVEN** ficha da org B
- **WHEN** secretario da org A tenta vincular
- **THEN** 404

### Requirement: Aceite versionado

Titular SHALL aceitar termos e politica na versao vigente. Aceite SHALL guardar documento, versao, base legal, instante, canal e autor; append-only. Sem aceite vigente, `GET /api/me/privacy` MUST devolver `consentRequired=true`. Responsavel legal SHALL aceitar pelo menor.

#### Scenario: Nova versao de politica

- **GIVEN** titular aceitou versao 1
- **WHEN** versao vigente vira 2
- **THEN** `consentRequired=true` ate novo aceite

### Requirement: Pedidos do titular

Titular SHALL abrir pedido `export`, `erasure` ou `correction`; secretario ou admin SHALL abrir no balcao. Pedido SHALL nascer `open` com prazo de 15 dias. Equipe com `privacy-requests.manage` SHALL listar e resolver/rejeitar com resposta. Tudo auditado. Listagem MUST ser isolada por tenant.

#### Scenario: Prazo legal

- **WHEN** titular abre pedido de exportacao
- **THEN** pedido `open` com prazo = abertura + 15 dias

#### Scenario: Pedidos isolados

- **GIVEN** pedido aberto na org B
- **WHEN** secretario da org A lista pedidos
- **THEN** pedido de B nao aparece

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

### Requirement: Eliminacao com guarda do prontuario

Admin SHALL resolver pedido `erasure` com `confirm=true`. Sistema SHALL anonimizar cadastro (nome substituto, CPF, celular, e-mail, endereco e nome social apagados, convenios e responsaveis removidos, conta desvinculada), cancelar consultas futuras e preservar prontuario, pagamentos e trilhas. Resposta SHALL citar base legal (RN-20). Sem `confirm` MUST dar 400.

#### Scenario: Anonimizacao preserva prontuario

- **GIVEN** paciente com prontuario e consulta futura
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** cadastro anonimizado, consulta futura cancelada, prontuario intacto

### Requirement: Registro de acessos visivel ao titular

Titular SHALL ver lista paginada de acessos ao proprio dado clinico e cadastral: instante, unidade, papel, nome do profissional e acao. Item MUST NOT conter dado clinico. Lista MUST ser isolada por tenant.

#### Scenario: Leitura de prontuario aparece

- **GIVEN** clinico leu o prontuario do titular
- **WHEN** titular abre o registro de acessos
- **THEN** ve instante, unidade, papel e nome do clinico, sem conteudo clinico
