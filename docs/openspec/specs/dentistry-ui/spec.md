# dentistry-ui Specification

## Purpose

Telas Odonto (Angular + Ionic, 360 px primeiro): odontograma, modo lista, folha do dente, salvar lote com evolucao, ver em data passada, plano de tratamento. Acao so com dentistry.write. 403 vira tela sem acesso, sem vazar dado.

## Requirements

### Requirement: Aba Odonto so para clinico

Ficha do paciente SHALL mostrar aba Odonto so com `dentistry.read` no contexto. Front so esconde; barreira e o back.

#### Scenario: Secretaria abre ficha

- **GIVEN** secretaria logada
- **WHEN** abre ficha do paciente
- **THEN** aba Odonto nao aparece

#### Scenario: Clinico fora de escopo

- **GIVEN** clinico sem consulta do paciente na unidade
- **WHEN** abre aba Odonto
- **THEN** tela mostra estado "sem acesso a este prontuario" sem dado clinico

### Requirement: Odontograma interativo mobile-first

Odontograma SHALL renderizar em 360 px sem rolagem da pagina na horizontal, alvo de toque >= 44 px, alternar permanente/decidua e mostrar legenda fixa. Condicao SHALL usar simbolo + cor + texto (nunca so cor). Em >= 992 px SHALL mostrar as duas arcadas completas.

#### Scenario: Toque no dente

- **GIVEN** clinico em escopo em 360 px
- **WHEN** toca no dente 36
- **THEN** abre folha com faces, condicoes, procedimentos do catalogo e historico do dente

#### Scenario: Alternar denticao

- **GIVEN** odontograma permanente
- **WHEN** clinico alterna para decidua
- **THEN** mostra dentes 51-85

### Requirement: Lista acessivel equivalente

Tela SHALL oferecer modo lista (dente, face, condicao/procedimento, status, data) com o mesmo conteudo do grafico e operavel por teclado e leitor de tela (RF-ODO-04).

#### Scenario: Leitor de tela

- **GIVEN** modo lista ativo
- **WHEN** usuario navega por teclado
- **THEN** cada marcacao e anunciada com dente, face e condicao, sem perda de informacao

### Requirement: Registrar alteracoes com evolucao

Salvar alteracoes do odontograma SHALL pedir texto de evolucao, criar a evolucao e enviar o lote. Falha SHALL manter as marcacoes pendentes na tela com mensagem clara. Marcacoes pendentes SHALL ser gravadas no rascunho do servidor com debounce de 1 s e MUST NOT ser gravadas em localStorage, sessionStorage ou IndexedDB. Sair da tela SHALL pedir confirmacao so se houver pendencia nao sincronizada.

#### Scenario: Salvar lote

- **GIVEN** 2 marcacoes pendentes
- **WHEN** clinico salva e preenche evolucao
- **THEN** evolucao criada, lote gravado e odontograma atualizado

#### Scenario: Erro de rede

- **GIVEN** 2 marcacoes pendentes
- **WHEN** envio falha
- **THEN** marcacoes continuam pendentes e alerta oferece tentar de novo

#### Scenario: Reload restaura

- **GIVEN** 2 marcacoes pendentes sincronizadas no rascunho
- **WHEN** clinico recarrega a pagina e abre o odontograma
- **THEN** banner oferece restaurar ou descartar as 2 marcacoes

#### Scenario: Conflito com estado salvo

- **GIVEN** rascunho com carie 36-O e o odontograma atual ja tem carie 36-O
- **WHEN** clinico restaura
- **THEN** essa marca sai do lote como ja registrada e as demais voltam pendentes

#### Scenario: Alterado em outro aparelho

- **GIVEN** rascunho mudou em outro aparelho
- **WHEN** autosave recebe 412
- **THEN** tela carrega a versao do servidor e avisa

### Requirement: Historico e data passada

Tela SHALL ter seletor "ver em" (date-time-picker proprio) que mostra o estado na data, somente leitura.

#### Scenario: Ver em data passada

- **GIVEN** odontograma com alteracoes em marco
- **WHEN** clinico escolhe 05/03
- **THEN** mostra estado da data e desabilita edicao

### Requirement: Tela de plano de tratamento

Tela SHALL listar versoes com status, mostrar itens por etapa com quantidade, valor e total (moeda pt-BR), permitir ao autor editar rascunho e ativar, e a outro clinico criar nova versao. Itens `done` SHALL aparecer marcados.

#### Scenario: Montar rascunho

- **GIVEN** clinico sem plano para o paciente
- **WHEN** cria rascunho, adiciona itens do catalogo em 2 etapas e ativa
- **THEN** versao 1 ativa com total exibido

#### Scenario: Rascunho de outro clinico

- **GIVEN** rascunho do clinico X
- **WHEN** clinico Y abre o plano
- **THEN** ve o rascunho somente leitura e acao "criar nova versao" nao aparece ate ativacao

### Requirement: Anular lancamento

Historico do dente SHALL oferecer "Anular" so em lancamento do proprio usuario, nao anulado, com `dentistry.write` e fora do modo "ver em". Acao SHALL abrir confirm-dialog destrutivo com motivo obrigatorio de 5 a 300 caracteres e aviso quando o item do plano volta a pendente. Lancamento anulado SHALL sumir do estado atual e aparecer no historico riscado, com rotulo "Anulado", motivo, autor e data. Erros 400, 403, 404, 409 e de rede SHALL ter mensagem clara; 403, 404 e 409 recarregam o historico.

#### Scenario: Anular proprio lancamento

- **GIVEN** clinico X ve no historico do 36 um lancamento seu
- **WHEN** toca em Anular, preenche motivo valido e confirma
- **THEN** toast "Lancamento anulado", marca some do odontograma e historico mostra riscado com motivo

#### Scenario: Lancamento de outro clinico

- **GIVEN** lancamento do clinico Y no historico
- **WHEN** clinico X abre o historico
- **THEN** acao Anular nao aparece

#### Scenario: Motivo curto

- **GIVEN** dialog de anulacao aberto
- **WHEN** motivo tem menos de 5 caracteres
- **THEN** botao Anular fica desabilitado

#### Scenario: Ja anulado

- **GIVEN** lancamento anulado em outro aparelho
- **WHEN** clinico confirma anulacao
- **THEN** alerta informa que ja foi anulado e historico recarrega
