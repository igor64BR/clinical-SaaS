## MODIFIED Requirements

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

## ADDED Requirements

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
