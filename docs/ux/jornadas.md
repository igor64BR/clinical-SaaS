# Jornadas

Formato: etapas, acao, tela (`W-*`), pensamento/emocao `[H]`, oportunidade. Backstage = o que o sistema faz sem o usuario ver.

## UC-01 Paciente se cadastra e agenda (Camila)

```mermaid
flowchart LR
  A[Link/QR] --> B[W-PUB-01 Pagina da clinica]
  B --> C[W-IAM-01 Criar conta]
  C --> D[W-IAM-02 Confirme o e-mail]
  D --> E[W-AGE-01 Unidade e profissional]
  E --> F[W-AGE-02 Data e horario]
  F --> G[W-AGE-03 Revisar]
  G -->|cobra no agendamento| H[W-PAG-01 Pagamento]
  G -->|sem cobranca| I[W-AGE-04 Confirmado]
  H --> I
```

| Etapa       | Acao                                  | Tela     | Pensamento `[H]`             | Oportunidade                                                       |
| ----------- | ------------------------------------- | -------- | ---------------------------- | ------------------------------------------------------------------ |
| Descobrir   | Abre link/QR, ve servicos com preco   | W-PUB-01 | "Quanto custa? Tem horario?" | Preco e duracao visiveis antes de pedir conta                      |
| Cadastrar   | Cria conta, aceita termos (RF-PAC-10) | W-IAM-01 | "Vao pedir tudo isso?"       | So 5 campos do RF-PAC-01 + senha; explicar por que pede CPF        |
| Confirmar   | Abre e-mail, toca no link             | W-IAM-02 | "Cade o e-mail?"             | Reenviar com contagem; servico escolhido preservado                |
| Escolher    | Unidade, profissional ou "qualquer"   | W-AGE-01 | "Tanto faz quem atende"      | "Qualquer profissional" como primeira opcao (RF-AGE-08)            |
| Horario     | Dia e horario livre                   | W-AGE-02 | "Esse horario e real?"       | So horario livre (RN-05); fuso da unidade (RN-04)                  |
| Revisar     | Confere resumo e politica             | W-AGE-03 | "E se eu precisar cancelar?" | Politica de cancelamento em 1 linha antes de pagar                 |
| Pagar       | Pix ou cartao, reserva 10 min         | W-PAG-01 | "Vou perder o horario?"      | Contador visivel; recusa permite outro meio sem perder (UC-01)     |
| Confirmacao | Ve consulta e status                  | W-AGE-04 | Alivio                       | Estado claro: `confirmada` ou `aguardando confirmacao` (RF-AGE-09) |

Backstage: reserva com constraint anti-dupla (RN-02), expira em 10 min (RN-01), evento no calendario externo (RF-AGE-04), notificacoes.
Meta: <= 6 toques apos escolher servico (RNF-USA-05). Contagem no wireframe: unidade(1) profissional(2) dia(3) horario(4) confirmar(5) pagar Pix(6).

## UC-02 Secretario agenda por telefone (Rogerio)

```mermaid
flowchart LR
  A[W-REC-01 Agenda do dia] --> B[W-PAC-01 Buscar paciente]
  B -->|achou| D[W-AGE-09 Novo agendamento]
  B -->|nao achou| C[W-PAC-02 Cadastro rapido]
  C --> D
  D --> E[W-PAG-02 Cobranca]
  E --> A
```

| Etapa     | Acao                           | Tela     | Pensamento `[H]`                  | Oportunidade                                             |
| --------- | ------------------------------ | -------- | --------------------------------- | -------------------------------------------------------- |
| Atender   | Telefone toca, abre busca      | W-REC-01 | "Rapido, paciente na linha"       | Busca sempre a um toque (atalho `/` no desktop)          |
| Buscar    | Digita nome, CPF ou telefone   | W-PAC-01 | "Ela tem cadastro?"               | Um campo so (RF-PAC-08); CPF duplicado avisa (RF-PAC-09) |
| Cadastrar | Nome, CPF, nascimento, celular | W-PAC-02 | "Nao da pra pedir tudo agora"     | Paciente sem conta e atendido; convite opcional          |
| Agendar   | Servico, profissional, horario | W-AGE-09 | "Esse horario bate com o Google?" | Servico oculto aparece para secretario (RF-CAT-02)       |
| Cobrar    | Balcao, link ou depois         | W-PAG-02 | "Ela paga quando chegar"          | Tres opcoes claras, sem bloquear o agendamento           |

Backstage: disponibilidade inclui free/busy externo (RF-AGE-03); conflito gera alerta (RF-AGE-06).

## UC-03 Paciente cancela e recebe estorno (Camila)

```mermaid
flowchart LR
  A[W-AGE-05 Minhas consultas] --> B[W-AGE-06 Detalhe]
  B --> C[W-AGE-07 Cancelar: valor do estorno]
  C --> D[W-AGE-08 Cancelada]
```

| Etapa     | Acao                               | Tela     | Pensamento `[H]`            | Oportunidade                                                         |
| --------- | ---------------------------------- | -------- | --------------------------- | -------------------------------------------------------------------- |
| Encontrar | Abre consultas futuras             | W-AGE-05 | "Onde esta minha consulta?" | Proxima consulta no topo da tela inicial                             |
| Decidir   | Abre detalhe, ve remarcar/cancelar | W-AGE-06 | "Remarcar sai mais barato?" | Remarcar antes de cancelar (RN-38)                                   |
| Cancelar  | Ve valor exato do estorno          | W-AGE-07 | "Quanto eu perco?"          | Valor em R$ e prazo antes do botao (RN-10/11); meio original (RN-13) |
| Concluir  | Ve status e prazo do estorno       | W-AGE-08 | Alivio ou frustracao        | Prazo do estorno por meio de pagamento                               |

Backstage: estorno via gateway (RF-PAG-06), evento externo removido (RF-AGE-04), notificacoes.
Variante clinica cancela: estorno integral sempre (RN-12); paciente so recebe aviso.

## UC-05 Primeira consulta com prontuario (Dra. Helena)

```mermaid
flowchart LR
  A[W-CLI-01 Minha agenda] --> B[W-CLI-02 Consulta]
  B --> C[W-PRO-01 Prontuario]
  C --> D[W-PRO-02 Anamnese opcional]
  C --> E[W-ODO-01 Odontograma]
  C --> F[W-PRO-03 Evolucao]
  F --> B
  B -->|Marcar realizada| A
```

| Etapa       | Acao                            | Tela     | Pensamento `[H]`         | Oportunidade                                             |
| ----------- | ------------------------------- | -------- | ------------------------ | -------------------------------------------------------- |
| Preparar    | Ve proximo paciente             | W-CLI-01 | "Quem e o proximo?"      | Proximo horario destacado; primeira consulta marcada     |
| Abrir       | Abre consulta e prontuario      | W-CLI-02 | "Tem alergia?"           | Alertas no topo (RF-PRO-03); vazio explica proximo passo |
| Anamnese    | Preenche se quiser              | W-PRO-02 | "Agora nao da tempo"     | Opcional e salvavel em partes (RF-PRO-01)                |
| Odontograma | Marca estado inicial dos dentes | W-ODO-01 | "Toque preciso no dente" | Dente com alvo >= 44 px; lista alternativa acessivel     |
| Evoluir     | Texto + procedimentos           | W-PRO-03 | "Vou escrever depois"    | Aviso: append-only, correcao so por adendo (RF-PRO-05)   |
| Fechar      | Marca realizada                 | W-CLI-02 | Pronto                   | Acao primaria unica no rodape (RF-AGE-14)                |

Backstage: toda leitura e escrita auditada (RF-PRO-08).

## UC-08 Tentativa de acesso indevido (Rogerio, Marcos, super admin)

| Etapa        | Acao                      | Tela     | Regra                                              |
| ------------ | ------------------------- | -------- | -------------------------------------------------- |
| Navegar      | Menu do papel nao clinico | W-SHL-01 | Nenhum destino clinico (arquitetura-informacao)    |
| Ver paciente | Abre cadastro do paciente | W-PAC-03 | Sem aba prontuario; sem contagem nem previa        |
| Forcar       | Cola URL de prontuario    | W-ERR-01 | API 403, tentativa auditada (RF-PRO-07, RF-AUD-01) |

Mensagem do 403 nao confirma se o prontuario existe nem expoe nome do paciente.
