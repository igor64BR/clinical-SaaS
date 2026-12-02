# Requisitos do MVP - ERP de clinicas (SaaS)

Status: **pronto para validacao**. Versao 1.2 (2026-11-30). v1.1 incorpora revisao independente; v1.2 fecha D-41..D-49 com o dono do produto. Restam `proposta`: D-37, D-39, D-40.
Dono do produto: Igor Baiocco. Decisoes de origem: `docs/decisoes/registro-decisoes-mvp.md` (D-xx).
Voz: caveman (curta, sem enfeite, todo fato mantido).

## 0. Como ler

Prioridade (MoSCoW adaptado):

| Rotulo      | Significado                                             | Regra                              |
| ----------- | ------------------------------------------------------- | ---------------------------------- |
| **Deve**    | MVP nao sai sem isto                                    | Bloqueia lancamento                |
| **Pode**    | Alto valor; entra no MVP se couber no prazo             | Primeira fila apos os Deve         |
| **Poderia** | Desejavel; pos-MVP por padrao                           | So com folga ou demanda de cliente |
| **Fora**    | Fora do MVP, registrado para nao virar escopo implicito | Exige nova decisao                 |

IDs: `RF-<MOD>-NN` funcional, `RNF-<AREA>-NN` nao funcional, `RN-NN` regra de negocio, `UC-NN` caso de uso.
Toda change OpenSpec cita os IDs que cobre. ID nao muda nem e reaproveitado.

## 1. Visao

ERP SaaS para clinicas de saude. Comeca por odontologia. Nucleo generico (cadastro, agenda, pagamento, notificacao, dashboard) + modulos de especialidade plugaveis. Escala para otorrino, pneumologia, hospitais.

Objetivos do MVP:

1. Paciente agenda, paga e gere consultas sozinho pelo celular.
2. Secretario opera agenda de varias unidades e clinicos sem conflito com calendario externo.
3. Clinico registra atendimento odontologico (anamnese, evolucao, odontograma, plano de tratamento).
4. Admin enxerga desempenho da(s) unidade(s). Super admin enxerga a plataforma.
5. Dado clinico protegido por LGPD e sigilo profissional desde o dia 1.

Fora do MVP (resumo): billing do SaaS, segunda especialidade implementada, paciente global entre organizacoes. Itens Poderia (TISS, prescricao certificada, onboarding self-service) sao pos-MVP por padrao. Detalhe na secao 9.

## 2. Glossario

| Termo                | Definicao                                                                                                                                                                                        |
| -------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Organizacao (tenant) | Cliente do SaaS. Rede ou grupo com 1..N unidades. Fronteira de isolamento de dados.                                                                                                              |
| Unidade              | Clinica fisica da organizacao. Tem endereco, fuso, expediente, servicos, politicas.                                                                                                              |
| Paciente             | Pessoa atendida. Cadastro por organizacao (D-05).                                                                                                                                                |
| Secretario           | Atendente/recepcao. Opera agenda e cadastro. Sem acesso clinico.                                                                                                                                 |
| Clinico              | Profissional de saude (dentista no MVP). Registro profissional obrigatorio (CRO).                                                                                                                |
| Admin                | Gestor de uma ou mais unidades da organizacao.                                                                                                                                                   |
| Super admin          | Operador da plataforma SaaS. Acima de todas as organizacoes.                                                                                                                                     |
| Servico              | Procedimento agendavel (ex.: avaliacao, limpeza). Tem duracao, preco, clinicos habilitados.                                                                                                      |
| Consulta             | Agendamento de um servico para paciente, clinico, unidade, data e hora.                                                                                                                          |
| Prontuario           | Conjunto de registros clinicos do paciente na organizacao: anamnese, evolucoes, odontograma, plano de tratamento, documentos. Unico por organizacao; leitura limitada por unidade (RN-23, D-41). |
| Responsavel legal    | Adulto que representa paciente menor ou incapaz (D-45).                                                                                                                                          |
| Conta de acesso      | Login global (e-mail + senha). Uma conta acessa varias organizacoes; cadastro e dados seguem por organizacao (D-42).                                                                             |
| Anamnese             | Questionario de saude preenchido pelo clinico (D-10).                                                                                                                                            |
| Evolucao             | Registro do atendimento. Append-only (D-12).                                                                                                                                                     |
| Adendo               | Complemento ou correcao de evolucao. Nunca altera o original.                                                                                                                                    |
| Odontograma          | Mapa dos dentes, notacao FDI, denticao permanente e decidua.                                                                                                                                     |
| Plano de tratamento  | Lista de procedimentos propostos com orcamento. Paciente aprova.                                                                                                                                 |
| Falta (no-show)      | Paciente nao compareceu sem cancelar.                                                                                                                                                            |
| Free/busy            | Ocupacao lida do calendario externo sem ler detalhe do evento.                                                                                                                                   |

## 3. Atores e permissoes

Hierarquia (D-03): paciente < secretario < clinico < admin < super admin.
Papel superior herda acoes do inferior **exceto** leitura de dado clinico (D-11).
Usuario pode ter mais de um papel (ex.: admin que tambem e clinico). Permissao = uniao dos papeis, sempre no escopo da unidade, **exceto dado clinico**: so o papel clinico ativo na unidade da acesso, auditando o papel usado. Super admin nunca acumula papel clinico (D-43).
Responsavel legal age pelo dependente com as permissoes de paciente, incluindo leitura clinica do dependente quando esta existir (D-45).

### 3.1 Matriz de permissoes (MVP)

Legenda: C criar, L ler, A alterar, X excluir/cancelar, `prop` = so o proprio, `unid` = unidades vinculadas, `org` = organizacao, `anon` = anonimizado e agregado, `-` = sem acesso.

| Recurso                                                                            | Paciente                                                                | Secretario                                        | Clinico                                | Admin                                                | Super admin                                              |
| ---------------------------------------------------------------------------------- | ----------------------------------------------------------------------- | ------------------------------------------------- | -------------------------------------- | ---------------------------------------------------- | -------------------------------------------------------- |
| Proprio perfil e conta                                                             | CLAX prop                                                               | CLAX prop                                         | CLAX prop                              | CLAX prop                                            | CLAX prop                                                |
| Cadastro de paciente                                                               | CLA prop                                                                | CLA unid                                          | CLA unid                               | CLA unid                                             | L org (suporte, motivo obrigatorio, auditado; RF-AUD-04) |
| Convenio do paciente                                                               | CLAX prop                                                               | CLAX unid                                         | CLAX unid                              | CLAX unid                                            | -                                                        |
| Forma de pagamento                                                                 | CLAX prop (tokenizada)                                                  | L mascarada unid                                  | L mascarada unid                       | L mascarada unid                                     | -                                                        |
| Consulta                                                                           | CLX prop                                                                | CLAX unid (servico visivel; sem conteudo clinico) | CLAX unid                              | CLAX unid (operacional; RN-36)                       | L anon                                                   |
| Agenda e expediente de clinico                                                     | L horarios livres                                                       | CLAX unid                                         | CLAX propria agenda + L unid           | CLAX unid                                            | -                                                        |
| Integracao de calendario                                                           | -                                                                       | CLAX unid                                         | CLAX propria                           | CLAX unid                                            | -                                                        |
| Servicos (incluir/ocultar/remover)                                                 | L visiveis                                                              | CLAX unid                                         | CLAX unid                              | CLAX unid                                            | -                                                        |
| Prontuario (anamnese, evolucao, odontograma)                                       | L resumo prop (Pode, D-13); exportacao integral sob pedido (Deve, D-44) | -                                                 | C/L unid (RN-23); A so adendo do autor | L anon                                               | L anon                                                   |
| Plano de tratamento e orcamento                                                    | L prop + aprovar                                                        | L valor e status (sem conteudo clinico)           | CL unid; A so autor                    | L anon                                               | L anon                                                   |
| Receitas e atestados                                                               | L prop (Pode)                                                           | -                                                 | CL unid                                | -                                                    | -                                                        |
| Pagamentos e estornos                                                              | L prop; pagar                                                           | CLX unid (estorno conforme RN)                    | CLX unid                               | CLX unid                                             | L anon                                                   |
| Politicas da unidade (cobranca, estorno, falta, confirmacao, antecedencia, prazos) | -                                                                       | L                                                 | L                                      | CLA unid                                             | L                                                        |
| Dashboards                                                                         | -                                                                       | L unid (operacional, RF-IND-10)                   | L unid (operacional + proprios)        | L unid (completo)                                    | L plataforma                                             |
| Usuarios e papeis da organizacao                                                   | -                                                                       | -                                                 | -                                      | CLAX unid (ate admin)                                | CLAX todos                                               |
| Organizacoes (tenants) e unidades                                                  | -                                                                       | -                                                 | -                                      | C unid na propria org; A unid vinculadas             | CLAX                                                     |
| Log de auditoria                                                                   | L acessos ao proprio prontuario (Poderia, RF-PAC-15)                    | -                                                 | -                                      | L unid (sem conteudo clinico; paciente por id opaco) | L plataforma                                             |

Nota: "L anon" = indicadores e contagens sem nome, CPF, contato ou texto livre clinico. Grupo com menos de 5 pacientes e suprimido (RN-30).
Responsavel legal: mesma coluna do paciente, aplicada ao dependente (RF-PAC-03, RN-37).

## 4. Modulos do monolito

| Modulo              | Sigla | Responsabilidade                                                      |
| ------------------- | ----- | --------------------------------------------------------------------- |
| Identidade e acesso | IAM   | Contas, login, papeis, tenant, sessoes                                |
| Organizacoes        | ORG   | Tenants, unidades, politicas, super admin                             |
| Pacientes           | PAC   | Cadastro, convenios, preferencias, LGPD do titular                    |
| Catalogo            | CAT   | Servicos, precos, habilitacao de clinicos                             |
| Agenda              | AGE   | Expediente, disponibilidade, consultas, calendario externo            |
| Pagamentos          | PAG   | Cobranca, gateway, estorno, conciliacao                               |
| Notificacoes        | NOT   | E-mail, WhatsApp, push, preferencias, templates                       |
| Prontuario          | PRO   | Anamnese, evolucao, adendo, documentos clinicos, auditoria clinica    |
| Odontologia         | ODO   | Odontograma, plano de tratamento, orcamento (modulo de especialidade) |
| Indicadores         | IND   | Dashboards e metricas                                                 |
| Auditoria           | AUD   | Trilha de auditoria transversal                                       |
| Busca publica       | BUS   | Pagina publica e busca de clinicas                                    |

Regra: modulo de especialidade (ODO) depende do nucleo; nucleo nunca depende de especialidade (RNF-ARQ-02).

## 5. Requisitos funcionais

### 5.1 IAM - Identidade e acesso

| ID        | Requisito                                                                                                                                                                       | Prioridade |
| --------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-IAM-01 | Cadastro de conta global com e-mail e senha (D-42). Confirmacao de e-mail obrigatoria antes do autoagendamento. Agendamento pelo secretario nao exige conta.                    | Deve       |
| RF-IAM-02 | Login com e-mail e senha. Emite access token JWT curto (15 min) e refresh token rotativo.                                                                                       | Deve       |
| RF-IAM-03 | Login social Google, Microsoft e Facebook (D-74), opcional por usuario. Vincula a conta existente pelo e-mail verificado.                                                       | Pode       |
| RF-IAM-04 | Recuperacao de senha por link de uso unico no e-mail, validade 30 min.                                                                                                          | Deve       |
| RF-IAM-05 | Logout encerra a sessao do dispositivo. "Sair de todos os dispositivos" revoga todos os refresh tokens.                                                                         | Deve       |
| RF-IAM-06 | Papeis por unidade. Um usuario pode ter papeis diferentes em unidades diferentes da mesma organizacao.                                                                          | Deve       |
| RF-IAM-07 | Convite de usuario (secretario, clinico, admin) por e-mail com link de aceite valido 7 dias.                                                                                    | Deve       |
| RF-IAM-08 | Clinico informa conselho (CRO no MVP), numero e UF. Campo obrigatorio para papel clinico.                                                                                       | Deve       |
| RF-IAM-09 | MFA por TOTP obrigatorio para clinico, admin e super admin.                                                                                                                     | Deve       |
| RF-IAM-13 | MFA por TOTP opcional para paciente e secretario.                                                                                                                               | Pode       |
| RF-IAM-10 | Bloqueio temporario apos 5 tentativas de login falhas em 15 min.                                                                                                                | Deve       |
| RF-IAM-11 | Login biometrico no app (Face ID / digital) apos primeiro login, via Capacitor.                                                                                                 | Pode       |
| RF-IAM-12 | Usuario com acesso a mais de uma unidade troca a unidade ativa sem novo login.                                                                                                  | Deve       |
| RF-IAM-15 | Apos login, usuario escolhe a organizacao (entra direto se so tiver uma). Link/QR de clinica entra direto nela. Troca de organizacao emite novo token com o tenant escolhido.   | Deve       |
| RF-IAM-14 | Admin valida registro profissional (CRO) do clinico antes de liberar escrita clinica. Admin inativa o registro; inativo bloqueia escrita e mantem leitura do historico proprio. | Deve       |
| RF-IAM-16 | Clinico pode divulgar o proprio numero (toggle no perfil, padrao desligado). Ligado, o paciente ve esse numero tambem nas consultas com ele (D-76).                             | Deve       |

### 5.2 ORG - Organizacoes e unidades

| ID        | Requisito                                                                                                                                                                                                                                                   | Prioridade |
| --------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-ORG-01 | Super admin cria organizacao (razao social, CNPJ, slug unico, responsavel) e convida o primeiro admin.                                                                                                                                                      | Deve       |
| RF-ORG-02 | Admin cadastra e edita unidades: nome, endereco com geolocalizacao, telefone, fuso, especialidade.                                                                                                                                                          | Deve       |
| RF-ORG-03 | Admin configura politicas por unidade: momento de cobranca, politica de estorno, politica de falta, confirmacao de autoagendamento, antecedencia minima e maxima de agendamento.                                                                            | Deve       |
| RF-ORG-04 | Super admin suspende e reativa organizacao. Suspensa bloqueia login de todos exceto super admin. Dados preservados. Canal de direitos do titular (RF-PAC-11/12) segue ativo via plataforma.                                                                 | Deve       |
| RF-ORG-05 | Admin personaliza logo e cor de destaque da organizacao (pagina publica, e-mails).                                                                                                                                                                          | Pode       |
| RF-ORG-06 | Admin vincula conta de recebimento do gateway por unidade ou organizacao (subconta Asaas).                                                                                                                                                                  | Deve       |
| RF-ORG-07 | Onboarding self-service de organizacao com trial.                                                                                                                                                                                                           | Poderia    |
| RF-ORG-08 | Planos e cobranca de assinatura do SaaS.                                                                                                                                                                                                                    | Fora       |
| RF-ORG-09 | Unidade tem telefone e WhatsApp (admin cadastra junto de RF-ORG-02). Paciente ve botoes Ligar e WhatsApp no detalhe da consulta, no card da proxima consulta e na pagina da clinica. WhatsApp aqui = link wa.me, nao e o canal de notificacao (D-37). D-76. | Deve       |

### 5.3 PAC - Pacientes

| ID        | Requisito                                                                                                                                                                                                                                                | Prioridade |
| --------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-PAC-01 | Autocadastro do paciente pela pagina publica da organizacao (link ou QR). Campos: nome, CPF, data de nascimento, e-mail, celular.                                                                                                                        | Deve       |
| RF-PAC-02 | Secretario cadastra paciente e envia convite para ativar a conta. Paciente sem conta pode ser atendido.                                                                                                                                                  | Deve       |
| RF-PAC-03 | Paciente menor ou incapaz tem responsavel legal vinculado (RN-37). Responsavel opera a conta do dependente. Um responsavel pode ter varios dependentes.                                                                                                  | Deve       |
| RF-PAC-04 | Paciente edita perfil: contato, endereco, nome social, foto. CPF so muda via secretario com auditoria.                                                                                                                                                   | Deve       |
| RF-PAC-05 | Paciente cadastra 0..N convenios: operadora, plano, numero da carteirinha, titular, validade.                                                                                                                                                            | Deve       |
| RF-PAC-06 | Convenio exibido como cartao visual. Cada campo tem botao copiar com feedback visual e tatil.                                                                                                                                                            | Deve       |
| RF-PAC-07 | Paciente cadastra 0..N cartoes de credito tokenizados no gateway e define um padrao. Debito e pago na hora, sem reuso salvo. Sistema nunca guarda PAN nem CVV.                                                                                           | Deve       |
| RF-PAC-08 | Busca de paciente por nome, CPF ou telefone em um campo, para secretario e clinico. CPF e telefone buscados por igualdade via blind index (RNF-SEG-10); nome por similaridade.                                                                           | Deve       |
| RF-PAC-09 | Deteccao de duplicidade por CPF dentro da organizacao. Bloqueia segundo cadastro com mesmo CPF.                                                                                                                                                          | Deve       |
| RF-PAC-10 | Aceite versionado de termos de uso e politica de privacidade no cadastro. Nova versao exige novo aceite no proximo login.                                                                                                                                | Deve       |
| RF-PAC-11 | Paciente exporta os proprios dados (JSON e PDF) em ate 15 dias (prazo LGPD). Inclui dados cadastrais, consultas, pagamentos e prontuario integral (D-44). Parte clinica gerada pelo sistema, sem leitura humana nao clinica; pedido e entrega auditados. | Deve       |
| RF-PAC-12 | Paciente solicita exclusao. Dado pessoal anonimizado; prontuario retido pelo prazo legal (RN-20). Resposta registrada.                                                                                                                                   | Deve       |
| RF-PAC-13 | Paciente ve historico de consultas (datas, servicos, clinicos, status, pagamentos).                                                                                                                                                                      | Deve       |
| RF-PAC-14 | Paciente ve o proprio historico clinico resumido, receitas e atestados (D-13).                                                                                                                                                                           | Pode       |
| RF-PAC-15 | Paciente ve quem acessou seu prontuario (log de acesso).                                                                                                                                                                                                 | Poderia    |
| RF-PAC-16 | Paciente global entre organizacoes (cadastro e prontuario unicos).                                                                                                                                                                                       | Fora       |
| RF-PAC-17 | Primeira entrada da conta numa organizacao nova: nome, e-mail e celular pre-preenchidos com consentimento; CPF e demais campos confirmados pelo paciente.                                                                                                | Deve       |
| RF-PAC-18 | Secretario, clinico e admin tem acoes rapidas Ligar e WhatsApp (wa.me) na ficha do paciente, na busca, no detalhe da consulta e nos itens da agenda (D-76).                                                                                              | Deve       |

### 5.4 CAT - Catalogo de servicos

| ID        | Requisito                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | Prioridade |
| --------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-CAT-01 | Secretario+ inclui servico: nome, descricao para paciente, categoria, duracao, preco particular, unidades, clinicos habilitados.                                                                                                                                                                                                                                                                                                                                                                      | Deve       |
| RF-CAT-02 | Ocultar servico: some do autoagendamento; continua agendavel por secretario+ (D-26).                                                                                                                                                                                                                                                                                                                                                                                                                  | Deve       |
| RF-CAT-03 | Remover servico: soft delete. Historico de consultas e relatorios preservados. Nao agendavel.                                                                                                                                                                                                                                                                                                                                                                                                         | Deve       |
| RF-CAT-04 | Preco por convenio por servico (tabela de precos).                                                                                                                                                                                                                                                                                                                                                                                                                                                    | Poderia    |
| RF-CAT-05 | Intervalo de preparo antes/depois do servico (buffer) por servico.                                                                                                                                                                                                                                                                                                                                                                                                                                    | Pode       |
| RF-CAT-06 | Catalogo padrao de servicos agendaveis odontologicos ao criar unidade odonto, editavel.                                                                                                                                                                                                                                                                                                                                                                                                               | Pode       |
| RF-CAT-07 | Servico tem lista de equipamentos e materiais (incluir/remover), duracao tipica e preco sugerido pelo sistema (ex.: media do catalogo padrao), editavel por secretario+, clinico e admin (D-77).                                                                                                                                                                                                                                                                                                      | Deve       |
| RF-CAT-08 | Desabilitar servico temporariamente com justificativa SEMPRE obrigatoria (so a equipe a ve). Ninguem agenda; paciente ve o servico como `Indisponivel no momento`, sem motivo. Ao confirmar, equipe decide sobre as consultas marcadas: manter, cancelar todas ou cancelar a partir de uma data, com a contagem. Cancelar = `cancelada_clinica` com estorno integral (RN-12) e aviso ao paciente. Reabilitar a qualquer momento. Diferente de ocultar (RF-CAT-02) e remover (RF-CAT-03) (D-77, D-80). | Deve       |

### 5.5 AGE - Agenda

| ID        | Requisito                                                                                                                                                                                                                                             | Prioridade |
| --------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-AGE-01 | Expediente por clinico por unidade: dias, faixas de horario, pausas, excecoes (feriado, folga).                                                                                                                                                       | Deve       |
| RF-AGE-02 | Clinico ou secretario conecta calendario Google ou Microsoft 365/Outlook via OAuth, por clinico ou por unidade.                                                                                                                                       | Deve       |
| RF-AGE-03 | Disponibilidade = expediente - consultas do sistema - ocupado no calendario externo (free/busy), incluindo ausencia (out-of-office) (D-20).                                                                                                           | Deve       |
| RF-AGE-04 | Consulta criada, remarcada ou cancelada grava, altera ou remove evento no calendario externo conectado. Conteudo do evento: "Consulta", iniciais do paciente e codigo opaco com link ao sistema. Nunca nome completo, servico ou dado clinico (D-46). | Deve       |
| RF-AGE-05 | Mudanca no calendario externo reflete na disponibilidade em ate 5 min (webhook/push notification do provedor, com polling de reserva).                                                                                                                | Deve       |
| RF-AGE-06 | Evento externo criado sobre consulta ja marcada gera alerta de conflito para secretario. Consulta nao e cancelada sozinha.                                                                                                                            | Deve       |
| RF-AGE-07 | Sem calendario conectado, agenda interna opera sozinha.                                                                                                                                                                                               | Deve       |
| RF-AGE-08 | Paciente autoagenda: escolhe servico, unidade, clinico (ou "qualquer"), data e horario livre (D-21).                                                                                                                                                  | Deve       |
| RF-AGE-09 | Unidade configura se autoagendamento entra como "confirmada" ou "aguardando confirmacao".                                                                                                                                                             | Deve       |
| RF-AGE-10 | Secretario+ agenda, remarca, cancela e confirma consultas em nome do paciente.                                                                                                                                                                        | Deve       |
| RF-AGE-11 | Visao de agenda por dia, semana e lista; filtro por unidade e clinico. Mobile: dia e lista.                                                                                                                                                           | Deve       |
| RF-AGE-12 | Horario reservado por 10 min durante o pagamento antecipado. Expirou sem pagar: libera.                                                                                                                                                               | Deve       |
| RF-AGE-13 | Paciente cancela ou remarca pelo app dentro da politica da unidade.                                                                                                                                                                                   | Deve       |
| RF-AGE-14 | Secretario ou clinico marca consulta como realizada ou falta.                                                                                                                                                                                         | Deve       |
| RF-AGE-20 | Secretario+ reverte realizada ou falta marcada por engano em ate 7 dias, com motivo e auditoria. Reverter falta desfaz retencao (RN-14) e contagem (RN-15).                                                                                           | Deve       |
| RF-AGE-21 | Contador de faltas por paciente por unidade. Bloqueio automatico de autoagendamento (RN-15). Secretario+ desbloqueia com motivo.                                                                                                                      | Deve       |
| RF-AGE-22 | Remarcacao segue RN-38: pagamento acompanha a consulta.                                                                                                                                                                                               | Deve       |
| RF-AGE-23 | Consulta em `aguardando_confirmacao` nao confirmada no prazo da unidade (padrao 24 h, nunca depois do inicio) vira `cancelada_clinica` com estorno integral.                                                                                          | Deve       |
| RF-AGE-15 | Check-in do paciente na recepcao (chegou).                                                                                                                                                                                                            | Pode       |
| RF-AGE-16 | Lista de espera: paciente avisado quando abre horario.                                                                                                                                                                                                | Poderia    |
| RF-AGE-17 | Consulta recorrente (ex.: manutencao mensal de aparelho).                                                                                                                                                                                             | Poderia    |
| RF-AGE-18 | Outros provedores de calendario (Apple/CalDAV) por adaptador.                                                                                                                                                                                         | Poderia    |
| RF-AGE-19 | Botao "adicionar ao meu calendario" (.ics) para paciente.                                                                                                                                                                                             | Pode       |

Estados da consulta: `aguardando_confirmacao`, `aguardando_pagamento`, `confirmada`, `realizada`, `cancelada_paciente`, `cancelada_clinica`, `falta`, `expirada`. Transicoes em RN-01.

### 5.6 PAG - Pagamentos

| ID        | Requisito                                                                                                                                                                                                                                                                                                                                         | Prioridade |
| --------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-PAG-01 | Cobranca via gateway por adaptador (porta). Asaas primeiro adaptador (D-15).                                                                                                                                                                                                                                                                      | Deve       |
| RF-PAG-02 | Meios: Pix (QR + copia e cola), cartao de credito e cartao de debito.                                                                                                                                                                                                                                                                             | Deve       |
| RF-PAG-03 | Momento da cobranca por unidade: no agendamento, no dia da consulta (link enviado), ou no balcao (D-16).                                                                                                                                                                                                                                          | Deve       |
| RF-PAG-04 | Pagamento no balcao registrado manualmente por secretario+ (dinheiro, maquininha, Pix fora do sistema), com comprovante opcional.                                                                                                                                                                                                                 | Deve       |
| RF-PAG-05 | Confirmacao de pagamento por webhook do gateway, idempotente. Status visivel em tempo real ao paciente.                                                                                                                                                                                                                                           | Deve       |
| RF-PAG-06 | Estorno automatico conforme politica da unidade (RN-10 a RN-13) no cancelamento.                                                                                                                                                                                                                                                                  | Deve       |
| RF-PAG-15 | Na falta, retencao de R% do pagamento antecipado e estorno automatico do restante (RN-14).                                                                                                                                                                                                                                                        | Deve       |
| RF-PAG-07 | Estorno manual por secretario+, total ou parcial, com motivo obrigatorio e auditoria. Sem limite de valor (D-49).                                                                                                                                                                                                                                 | Deve       |
| RF-PAG-08 | Split: valor cai na subconta da unidade/organizacao. Taxa de plataforma configuravel (0 no MVP).                                                                                                                                                                                                                                                  | Deve       |
| RF-PAG-09 | Recibo por e-mail a cada pagamento e estorno.                                                                                                                                                                                                                                                                                                     | Deve       |
| RF-PAG-10 | Pagamento do orcamento do plano de tratamento, a vista ou parcelado no cartao.                                                                                                                                                                                                                                                                    | Pode       |
| RF-PAG-11 | Conciliacao diaria: divergencia entre sistema e gateway vira alerta para admin.                                                                                                                                                                                                                                                                   | Pode       |
| RF-PAG-12 | Emissao de nota fiscal de servico (NFS-e).                                                                                                                                                                                                                                                                                                        | Poderia    |
| RF-PAG-13 | Boleto.                                                                                                                                                                                                                                                                                                                                           | Poderia    |
| RF-PAG-14 | Faturamento de convenio (TISS).                                                                                                                                                                                                                                                                                                                   | Poderia    |
| RF-PAG-16 | Pagar na clinica: opcao sempre disponivel ao paciente no passo de pagamento, como link discreto abaixo das opcoes digitais. Consulta fica reservada com status `Pagamento na clinica`; secretario registra no balcao (RF-PAG-04). Sem pagamento antecipado nao ha retencao (RN-14); contador e bloqueio por faltas (RN-15) seguem valendo (D-75). | Deve       |

### 5.7 NOT - Notificacoes

| ID        | Requisito                                                                                                                                                                                                                                     | Prioridade |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-NOT-01 | Canais: e-mail, WhatsApp e push (app e web) (D-23).                                                                                                                                                                                           | Deve       |
| RF-NOT-02 | E-mail transacional sempre enviado; usuario nao desativa.                                                                                                                                                                                     | Deve       |
| RF-NOT-03 | Usuario liga/desliga WhatsApp e push por tipo de notificacao nas configuracoes. WhatsApp exige opt-in explicito registrado (padrao desligado) e aceita opt-out por resposta. Push exige permissao do sistema operacional.                     | Deve       |
| RF-NOT-12 | Transporte de push (D-38): app aberto por WebSocket (SignalR); web por Web Push (VAPID); iOS por APNs direto; Android com app fechado por FCM apenas como transporte.                                                                         | Deve       |
| RF-NOT-04 | Eventos: conta criada, convite, consulta criada/confirmada/remarcada/cancelada/expirada, lembrete 24 h e 2 h antes, falta registrada, pagamento confirmado/recusado/estornado, plano de tratamento para aprovar, conflito de agenda (equipe). | Deve       |
| RF-NOT-11 | Evento "documento disponivel" (receita, atestado, anexo), junto com RF-PRO-10.                                                                                                                                                                | Pode       |
| RF-NOT-05 | Push, previa e corpo de WhatsApp e assunto de e-mail nunca contem dado clinico nem nome de servico ou procedimento (RN-31).                                                                                                                   | Deve       |
| RF-NOT-06 | WhatsApp por templates pre-aprovados no provedor (adaptador, D-37), com link para o app.                                                                                                                                                      | Deve       |
| RF-NOT-07 | Paciente confirma ou cancela consulta pelo link do lembrete.                                                                                                                                                                                  | Pode       |
| RF-NOT-08 | Central de notificacoes no app (historico).                                                                                                                                                                                                   | Pode       |
| RF-NOT-09 | SMS como canal de reserva.                                                                                                                                                                                                                    | Poderia    |
| RF-NOT-10 | Template de mensagem editavel por organizacao.                                                                                                                                                                                                | Poderia    |

### 5.8 PRO - Prontuario (nucleo clinico)

Casos de uso detalhados: UC-05 a UC-08.

| ID        | Requisito                                                                                                                                                                         | Prioridade |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-PRO-01 | Clinico preenche anamnese na primeira consulta ou depois. Formulario padrao da especialidade. Opcional: cadastro simples nao exige prontuario.                                    | Deve       |
| RF-PRO-02 | Anamnese tem versoes. Atualizacao cria nova versao; anteriores ficam legiveis.                                                                                                    | Deve       |
| RF-PRO-03 | Alertas clinicos (alergias, condicoes criticas) destacados no topo do prontuario para clinicos.                                                                                   | Deve       |
| RF-PRO-04 | Clinico registra evolucao por consulta: texto, procedimentos e dados estruturados de especialidade via ponto de extensao (RF-ODO-10).                                             | Deve       |
| RF-PRO-05 | Evolucao append-only. Correcao so por adendo do autor, com data, hora e motivo (D-12).                                                                                            | Deve       |
| RF-PRO-06 | Clinico com papel ativo le o prontuario do paciente que tem ou teve consulta em unidade onde o clinico atua (RN-23). So autor adenda o proprio registro (D-11).                   | Deve       |
| RF-PRO-07 | Usuario sem papel clinico ativo na unidade (secretario, admin, super admin, outro clinico fora do escopo) nunca le conteudo do prontuario. API nega com 403 e audita a tentativa. | Deve       |
| RF-PRO-08 | Todo acesso (leitura e escrita) ao prontuario gera registro de auditoria: quem, quando, unidade, paciente, recurso.                                                               | Deve       |
| RF-PRO-09 | Retencao minima de 20 anos a partir do ultimo registro. Exclusao fisica bloqueada nesse prazo.                                                                                    | Deve       |
| RF-PRO-10 | Clinico emite receita e atestado em PDF com dados do clinico (CRO). Disponivel ao paciente no app e enviado por e-mail (D-14).                                                    | Pode       |
| RF-PRO-11 | Anexos clinicos (imagem, raio-X, PDF) no prontuario.                                                                                                                              | Pode       |
| RF-PRO-12 | Assinatura digital ICP-Brasil em evolucao, receita e atestado.                                                                                                                    | Pode       |
| RF-PRO-13 | Prescricao digital certificada (Memed ou similar).                                                                                                                                | Poderia    |
| RF-PRO-14 | Leitura por clinicos de unidades onde o paciente nunca foi atendido, com consentimento do paciente.                                                                               | Poderia    |
| RF-PRO-15 | Modelos de evolucao (texto padrao) por clinico.                                                                                                                                   | Pode       |

### 5.9 ODO - Modulo odontologico

| ID        | Requisito                                                                                                                                                                                                                                     | Prioridade |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-ODO-01 | Odontograma interativo, notacao FDI, denticao permanente (11-48) e decidua (51-85), alternavel.                                                                                                                                               | Deve       |
| RF-ODO-02 | Marcacao por dente e face (M, D, O/I, V, L/P): condicao existente e procedimento planejado ou realizado, com legenda fixa.                                                                                                                    | Deve       |
| RF-ODO-03 | Historico do odontograma: cada alteracao datada e ligada a evolucao. Estado em data passada consultavel.                                                                                                                                      | Deve       |
| RF-ODO-04 | Alternativa acessivel em lista (dente, face, condicao) equivalente ao grafico.                                                                                                                                                                | Deve       |
| RF-ODO-05 | Plano de tratamento: procedimentos por dente/face, quantidade, valor, ordem/etapas. So o autor altera; outro clinico cria nova versao.                                                                                                        | Deve       |
| RF-ODO-11 | Catalogo de procedimentos odontologicos por unidade: codigo, nome, preco padrao, servico agendavel vinculado (define duracao da sessao). Catalogo inicial padrao editavel.                                                                    | Deve       |
| RF-ODO-06 | Orcamento gerado do plano. Paciente (ou responsavel) aprova total ou parcialmente pelo app, com registro de data, hora e versao. Paciente sem conta: aprovacao presencial registrada pelo clinico com aceite assinado na tela do dispositivo. | Deve       |
| RF-ODO-07 | Plano aprovado gera procedimentos pendentes; realizado na evolucao baixa o pendente. Secretario agenda sessoes pelo servico vinculado (RF-ODO-11).                                                                                            | Deve       |
| RF-ODO-08 | Secretario ve valor e status do orcamento (para cobranca e agendamento), sem conteudo clinico.                                                                                                                                                | Deve       |
| RF-ODO-09 | Periograma.                                                                                                                                                                                                                                   | Poderia    |
| RF-ODO-10 | Ponto de extensao para especialidades: formulario de anamnese, mapa anatomico, dados estruturados de evolucao e catalogo proprios, sem mudar o nucleo. Odonto e a primeira implementacao.                                                     | Deve       |

### 5.10 IND - Indicadores e dashboards

| ID        | Requisito                                                                                                                                                            | Prioridade |
| --------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-IND-01 | Periodos: semana, mes, trimestre, semestre, ano, e intervalo livre. Comparacao com periodo anterior.                                                                 | Deve       |
| RF-IND-02 | Filtros: unidade, clinico, servico. Filtro persiste por usuario.                                                                                                     | Deve       |
| RF-IND-03 | Metricas: consultas agendadas, realizadas, canceladas (paciente x clinica), faltas, taxa de ocupacao, receita, ticket medio, novos pacientes (D-25).                 | Deve       |
| RF-IND-04 | Escopo por papel: secretario e clinico = unidades vinculadas (operacional); admin = unidades vinculadas completo; super admin = plataforma e por organizacao.        | Deve       |
| RF-IND-05 | Indicador clinico so agregado e anonimizado para admin e super admin (RN-30). Supressao k<5 vale tambem para combinacao de filtros que exponha servico por paciente. | Deve       |
| RF-IND-06 | Grafico com tabela alternativa acessivel.                                                                                                                            | Deve       |
| RF-IND-07 | Exportacao CSV/PDF do dashboard.                                                                                                                                     | Pode       |
| RF-IND-08 | Super admin: organizacoes ativas, usuarios ativos, volume de consultas e pagamentos, falhas de integracao.                                                           | Deve       |
| RF-IND-09 | Indicadores de plano de tratamento: orcado x aprovado x realizado.                                                                                                   | Pode       |
| RF-IND-10 | Metricas por papel (tabela abaixo).                                                                                                                                  | Deve       |

| Metrica                                   | Secretario | Clinico        | Admin | Super admin    |
| ----------------------------------------- | ---------- | -------------- | ----- | -------------- |
| Agendadas, realizadas, canceladas, faltas | unid       | unid           | unid  | plataforma/org |
| Ocupacao                                  | unid       | proprio + unid | unid  | plataforma/org |
| Receita, ticket medio                     | -          | proprio        | unid  | plataforma/org |
| Novos pacientes                           | unid       | proprio        | unid  | plataforma/org |

Definicoes: ocupacao = minutos agendados / minutos de expediente disponivel. Ticket medio = receita liquida / consultas pagas. Novo paciente = primeira consulta realizada na organizacao no periodo.

### 5.11 AUD - Auditoria

| ID        | Requisito                                                                                                                               | Prioridade |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-AUD-01 | Trilha imutavel de eventos sensiveis: login, mudanca de papel, acesso a prontuario, estorno, exportacao, exclusao, mudanca de politica. | Deve       |
| RF-AUD-02 | Registro: ator, papel, tenant, unidade, acao, recurso, data/hora UTC, IP, resultado. Sem conteudo clinico no log.                       | Deve       |
| RF-AUD-03 | Admin consulta auditoria da unidade (sem conteudo clinico). Super admin, da plataforma.                                                 | Deve       |
| RF-AUD-04 | Acesso de suporte do super admin a dado cadastral de organizacao exige motivo e e auditado. Nunca inclui dado clinico.                  | Deve       |
| RF-AUD-05 | Retencao da auditoria: 20 anos para eventos de prontuario; 5 anos para os demais.                                                       | Deve       |

### 5.12 BUS - Pagina e busca publica

| ID        | Requisito                                                                                                      | Prioridade |
| --------- | -------------------------------------------------------------------------------------------------------------- | ---------- |
| RF-BUS-01 | Pagina publica da organizacao por slug: unidades, enderecos, servicos visiveis, botao agendar. QR code gerado. | Deve       |
| RF-BUS-02 | Busca publica de clinicas no app por distancia (geolocalizacao), cidade ou bairro (D-27).                      | Pode       |
| RF-BUS-03 | Organizacao escolhe aparecer ou nao na busca publica.                                                          | Pode       |

## 6. Regras de negocio

| ID    | Regra                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| ----- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| RN-01 | Ordem: `aguardando_pagamento` (se cobranca no agendamento) -> `aguardando_confirmacao` (se unidade exige) -> `confirmada` -> `realizada` ou `falta`. Antes de `realizada`/`falta`: pode ir a `cancelada_paciente` ou `cancelada_clinica`. `aguardando_pagamento` sem pagamento em 10 min -> `expirada`. `aguardando_confirmacao` sem confirmacao no prazo -> `cancelada_clinica` (RF-AGE-23). `realizada` e `falta` so revertem por RF-AGE-20. |
| RN-02 | Nao existe dupla reserva: mesmo clinico, intervalos sobrepostos, estados ativos (`aguardando_pagamento`, `aguardando_confirmacao`, `confirmada`). Garantido no banco (constraint de exclusao).                                                                                                                                                                                                                                                 |
| RN-03 | Agendamento respeita antecedencia minima e maxima da unidade.                                                                                                                                                                                                                                                                                                                                                                                  |
| RN-04 | Horario e exibido e gravado no fuso da unidade; armazenado em UTC.                                                                                                                                                                                                                                                                                                                                                                             |
| RN-05 | Paciente so ve horarios realmente livres (RF-AGE-03), nunca horario que depois falha por conflito conhecido.                                                                                                                                                                                                                                                                                                                                   |
| RN-10 | Cancelamento pelo paciente ate X horas antes (X por unidade): estorno integral.                                                                                                                                                                                                                                                                                                                                                                |
| RN-11 | Cancelamento pelo paciente depois de X horas: estorno de P% (P por unidade, 0 a 100).                                                                                                                                                                                                                                                                                                                                                          |
| RN-12 | Cancelamento pela clinica: estorno integral sempre, independe do prazo.                                                                                                                                                                                                                                                                                                                                                                        |
| RN-13 | Estorno segue o meio original (Pix devolve Pix; cartao estorna no cartao).                                                                                                                                                                                                                                                                                                                                                                     |
| RN-14 | Falta: unidade configura retencao de R% do pagamento antecipado (0 a 100).                                                                                                                                                                                                                                                                                                                                                                     |
| RN-15 | Apos N faltas em M meses (por unidade), autoagendamento bloqueado; so secretario agenda. Secretario+ desbloqueia com motivo.                                                                                                                                                                                                                                                                                                                   |
| RN-16 | Pagamento no balcao nao passa pelo gateway; estorno dele e registro manual.                                                                                                                                                                                                                                                                                                                                                                    |
| RN-20 | Prontuario retido no minimo 20 anos apos ultimo registro. Pedido de exclusao do titular anonimiza dado cadastral, preserva prontuario e informa ao titular a base legal.                                                                                                                                                                                                                                                                       |
| RN-21 | Evolucao nunca e editada nem apagada. Adendo referencia o original.                                                                                                                                                                                                                                                                                                                                                                            |
| RN-22 | So clinico com registro profissional ativo escreve no prontuario.                                                                                                                                                                                                                                                                                                                                                                              |
| RN-23 | Prontuario unico por organizacao. Leitura so por clinico com papel ativo em unidade onde o paciente tem ou teve consulta (D-41). Paciente em duas organizacoes tem dois prontuarios independentes.                                                                                                                                                                                                                                             |
| RN-30 | Visao anonimizada: sem identificador direto (nome, CPF, contato, foto) nem texto livre clinico. Grupo com menos de 5 pacientes e suprimido.                                                                                                                                                                                                                                                                                                    |
| RN-31 | Notificacao fora do app (push, WhatsApp, assunto de e-mail) nunca contem dado clinico.                                                                                                                                                                                                                                                                                                                                                         |
| RN-32 | Remover servico nao afeta consultas ja marcadas; secretario recebe lista das futuras para tratar.                                                                                                                                                                                                                                                                                                                                              |
| RN-33 | Ocultar servico nao cancela consultas marcadas.                                                                                                                                                                                                                                                                                                                                                                                                |
| RN-34 | Usuario so ve dados das unidades em que tem papel, dentro do proprio tenant.                                                                                                                                                                                                                                                                                                                                                                   |
| RN-35 | Orcamento aprovado e imutavel; mudanca gera nova versao para nova aprovacao.                                                                                                                                                                                                                                                                                                                                                                   |
| RN-36 | Admin e super admin nunca veem nome de servico junto de paciente identificado fora do escopo operacional da unidade; em visao agregada, so contagens (RN-30).                                                                                                                                                                                                                                                                                  |
| RN-37 | Responsavel legal: vinculo declarado no cadastro e conferido por secretario com documento na primeira consulta. Consentimento LGPD do menor dado pelo responsavel (LGPD art. 14). Aos 18 anos o vinculo encerra e o paciente assume a conta.                                                                                                                                                                                                   |
| RN-38 | Remarcacao dentro do prazo de estorno integral (RN-10): pagamento transferido. Fora do prazo: tratada como cancelamento (RN-11) + novo agendamento. Remarcacao pela clinica: sempre transfere sem custo.                                                                                                                                                                                                                                       |
| RN-39 | Papeis LGPD: organizacao e controladora dos dados de seus pacientes; plataforma e operadora. Plataforma e controladora dos dados de conta dos usuarios internos e do super admin.                                                                                                                                                                                                                                                              |

## 7. Casos de uso principais

Formato curto. Detalhe vira spec OpenSpec na change correspondente.

**UC-01 Paciente se cadastra e agenda (autoagendamento)**
Ator: paciente. Pre: organizacao ativa com servico visivel.

1. Abre link/QR da organizacao. 2. Cria conta (RF-PAC-01, RF-PAC-10). 3. Confirma e-mail. 4. Escolhe servico, unidade, clinico, horario (RF-AGE-08). 5. Se cobranca no agendamento: paga Pix ou cartao com horario reservado 10 min (RF-AGE-12). 6. Recebe confirmacao por e-mail + canais ativos.
   Alternativos: pagamento recusado -> outro meio sem perder reserva ate expirar. Unidade exige confirmacao -> estado `aguardando_confirmacao`.

**UC-02 Secretario agenda para paciente por telefone**
Busca paciente (RF-PAC-08) ou cadastra (RF-PAC-02). Agenda (RF-AGE-10). Pode registrar pagamento no balcao (RF-PAG-04) ou enviar link.

**UC-03 Cancelamento e estorno**
Paciente cancela pelo app (RF-AGE-13). Sistema calcula estorno pela politica (RN-10/11) e mostra valor antes de confirmar. Estorno via gateway (RF-PAG-06). Evento externo removido (RF-AGE-04). Notificacoes enviadas.
Variante: clinica cancela -> estorno integral (RN-12).

**UC-04 Conectar calendario externo**
Clinico ou secretario autoriza Google/Microsoft (RF-AGE-02). Sistema importa free/busy, assina mudancas. Disponibilidade recalculada (RF-AGE-03).

**UC-05 Primeira consulta com prontuario (cadastro simples -> prontuario opcional)**
Pre: paciente cadastrado so com dados basicos (sem prontuario).

1. Clinico abre consulta do dia. 2. Abre prontuario: vazio. 3. Opcional: preenche anamnese (RF-PRO-01). 4. Registra odontograma inicial (RF-ODO-01/02). 5. Registra evolucao (RF-PRO-04). 6. Marca consulta realizada (RF-AGE-14).
   Origem dos dados: tudo informado ao clinico pelo paciente na consulta ou observado no exame. Paciente e secretario nao preenchem dado clinico.

**UC-06 Plano de tratamento e aprovacao**
Clinico monta plano no odontograma (RF-ODO-05). Orcamento enviado ao paciente (RF-NOT-04). Paciente aprova no app (RF-ODO-06). Secretario ve valor/status e agenda as sessoes (RF-ODO-08).

**UC-07 Correcao de evolucao**
Clinico autor abre evolucao, cria adendo com motivo (RF-PRO-05). Original intacto. Auditoria registra.

**UC-08 Tentativa de acesso indevido**
Secretario, admin, super admin ou clinico fora do escopo tenta abrir prontuario identificado. API retorna 403, evento auditado (RF-PRO-07, RF-AUD-01). UI nunca oferece o link.

**UC-09 Admin analisa desempenho**
Admin abre dashboard, escolhe trimestre e unidade (RF-IND-01/02), compara com trimestre anterior, exporta (Pode).

**UC-10 Super admin cria organizacao**
Cria tenant (RF-ORG-01), convida admin, admin cria unidades e vincula subconta de pagamento (RF-ORG-06).

**UC-11 Titular exerce direito LGPD**
Paciente pede exportacao (RF-PAC-11) ou exclusao (RF-PAC-12). Exclusao anonimiza cadastro e preserva prontuario (RN-20).

## 8. Requisitos nao funcionais

### 8.1 Arquitetura

| ID         | Requisito                                                                                                                                                    | Prioridade |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ | ---------- |
| RNF-ARQ-01 | Monolito modular .NET 10. Um deploy. Modulos da secao 4 com fronteiras explicitas (projeto por modulo, contratos publicos).                                  | Deve       |
| RNF-ARQ-02 | Dependencia so do modulo de especialidade para o nucleo, nunca o inverso. Testes de arquitetura (ex.: NetArchTest) garantem.                                 | Deve       |
| RNF-ARQ-03 | Comunicacao entre modulos por interface publica ou evento de dominio in-process. Efeito externo (e-mail, gateway, calendario) via outbox transacional.       | Deve       |
| RNF-ARQ-04 | Integracoes externas atras de portas/adaptadores: gateway de pagamento, calendario, e-mail, WhatsApp, push, armazenamento. Trocar provedor nao muda dominio. | Deve       |
| RNF-ARQ-05 | AutoMapper so na borda (DTO <-> modelo de aplicacao). Dominio nao conhece AutoMapper. Licenca Community no dev; comercial antes da producao (D-33).          | Deve       |
| RNF-ARQ-06 | API REST versionada (`/api/v1`), contrato OpenAPI gerado e publicado; cliente TS do front gerado do contrato.                                                | Deve       |
| RNF-ARQ-07 | Front: Angular standalone + Ionic + Capacitor, um codigo para web, Android e iOS (D-07).                                                                     | Deve       |
| RNF-ARQ-08 | Jobs em background (lembretes, sync de calendario, conciliacao) no proprio monolito, com fila persistente e retry.                                           | Deve       |

### 8.2 Multi-tenant e dados

| ID         | Requisito                                                                                                                                                                                                                                 | Prioridade |
| ---------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RNF-TEN-01 | Toda tabela de negocio tem `tenant_id`. Row Level Security do PostgreSQL ativa por tenant.                                                                                                                                                | Deve       |
| RNF-TEN-02 | Tenant da requisicao vem do token emitido apos escolha da organizacao (RF-IAM-15); nunca de parametro livre do cliente. Identidade e global; papeis e dados sao por tenant.                                                               | Deve       |
| RNF-TEN-03 | Teste automatizado de isolamento entre tenants em todo endpoint com dado.                                                                                                                                                                 | Deve       |
| RNF-TEN-04 | Cache Redis com chave prefixada por tenant.                                                                                                                                                                                               | Deve       |
| RNF-TEN-05 | Contexto de tenant sem token de usuario: pagina publica resolve tenant pelo slug; webhook deriva tenant do registro referenciado (pagamento, assinatura de calendario); job carrega tenant do item da fila. Nunca do corpo da requisicao. | Deve       |
| RNF-TEN-06 | Leitura cross-tenant (busca publica, indicadores de plataforma, super admin) usa papel de banco dedicado, somente leitura, sobre visoes sem dado clinico, com auditoria. RNF-TEN-03 cobre esses caminhos.                                 | Deve       |
| RNF-DAD-01 | PostgreSQL relacional. Migrations versionadas (EF Core). Extensoes instaladas sob demanda via migration (ex.: `btree_gist` para RN-02, `postgis` ou `earthdistance` para busca por distancia, `pg_trgm` para busca de paciente).          | Deve       |
| RNF-DAD-02 | Datas em UTC (`timestamptz`); fuso aplicado na borda. Dinheiro em `numeric(12,2)` + moeda BRL.                                                                                                                                            | Deve       |

### 8.3 Seguranca e privacidade (LGPD, sigilo)

| ID          | Requisito                                                                                                                                                                                                   | Prioridade |
| ----------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RNF-SEG-01  | TLS 1.2+ em todo trafego. HSTS.                                                                                                                                                                             | Deve       |
| RNF-SEG-02  | Criptografia em repouso (servico gerenciado) + criptografia de campo para dado clinico sensivel e CPF.                                                                                                      | Deve       |
| RNF-SEG-03  | Senha com hash do Identity (PBKDF2 padrao ou superior). Politica minima 10 caracteres.                                                                                                                      | Deve       |
| RNF-SEG-04  | Autorizacao por politica no back-end em todo endpoint (papel + unidade + tenant). Front so esconde; nunca e a barreira.                                                                                     | Deve       |
| RNF-SEG-05  | OWASP ASVS nivel 2 como referencia. OWASP Top 10 verificado na CI (SAST + dependencias).                                                                                                                    | Deve       |
| RNF-SEG-06  | Dados de cartao nunca tocam o servidor: tokenizacao no gateway (escopo PCI SAQ A).                                                                                                                          | Deve       |
| RNF-SEG-07  | Segredos em cofre (Azure Key Vault). Nada de segredo no repo.                                                                                                                                               | Deve       |
| RNF-SEG-08  | Log sem dado pessoal sensivel nem clinico. Mascaramento de CPF, e-mail, telefone.                                                                                                                           | Deve       |
| RNF-SEG-09  | Rate limiting em login, cadastro e endpoints publicos.                                                                                                                                                      | Deve       |
| RNF-SEG-10  | Campos criptografados pesquisaveis (CPF, telefone) com blind index HMAC por tenant para igualdade e unicidade (RF-PAC-09).                                                                                  | Deve       |
| RNF-LGPD-01 | Dados hospedados no Brasil (D-30).                                                                                                                                                                          | Deve       |
| RNF-LGPD-02 | Registro de base legal por finalidade de tratamento (tutela da saude para prontuario; execucao de contrato para agenda/pagamento).                                                                          | Deve       |
| RNF-LGPD-03 | Inventario de dados pessoais e sensiveis mantido em `docs/`.                                                                                                                                                | Deve       |
| RNF-LGPD-04 | Relatorio de impacto (RIPD) antes do lancamento.                                                                                                                                                            | Deve       |
| RNF-LGPD-05 | Suboperadores (gateway, Meta, Microsoft, Google, Azure, provedores de push e e-mail) listados na politica de privacidade, com o dado enviado a cada um (ex.: calendario recebe so iniciais e codigo, D-46). | Deve       |
| RNF-LGPD-06 | Encarregado (DPO) e canal do titular publicados na pagina publica e no app.                                                                                                                                 | Deve       |
| RNF-LGPD-07 | Procedimento de incidente de seguranca: deteccao, registro, avaliacao de risco e comunicacao a ANPD e titulares no prazo regulamentar.                                                                      | Deve       |

### 8.4 Desempenho, disponibilidade e recuperacao

| ID         | Requisito                                                                                                                                                | Prioridade |
| ---------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RNF-DES-01 | API p95 < 300 ms em leitura e escrita comuns, sob carga de referencia (hipotese: 100 req/s, revisar com P-08). Excluidas chamadas sincronas a terceiros. | Deve       |
| RNF-DES-02 | Front mobile: LCP < 2,5 s, INP < 200 ms, CLS < 0,1 em 4G lento. JS inicial < 200 KB gzip.                                                                | Deve       |
| RNF-DES-03 | Calculo de disponibilidade < 500 ms para 1 clinico x 30 dias.                                                                                            | Deve       |
| RNF-DIS-01 | SLO de disponibilidade mensal 99,5% (D-32).                                                                                                              | Deve       |
| RNF-DIS-02 | RPO 24 h, RTO 4 h. Backup diario automatizado com restauracao testada por trimestre.                                                                     | Deve       |
| RNF-DIS-03 | Falha de provedor externo (calendario, WhatsApp, gateway) degrada a funcao, nao derruba o sistema. Retry com backoff e alerta.                           | Deve       |

### 8.5 Usabilidade e acessibilidade

| ID         | Requisito                                                                                                                       | Prioridade |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RNF-USA-01 | Mobile-first: toda tela projetada e validada primeiro em 360 px (skill `mobile-first-ui`).                                      | Deve       |
| RNF-USA-02 | Experiencia mobile igual ou melhor que desktop em todas as funcoes do paciente e do secretario.                                 | Deve       |
| RNF-USA-03 | WCAG 2.2 AA em web e app (D-32). Alvo de toque >= 44 px.                                                                        | Deve       |
| RNF-USA-04 | Heuristicas de Nielsen e regras de UX writing aplicadas e registradas por tela (skill `ux-design-implementation`).              | Deve       |
| RNF-USA-05 | Paciente agenda consulta (cadastro ja feito) em <= 3 min e <= 6 toques apos escolher o servico, medido em teste de usabilidade. | Deve       |
| RNF-USA-06 | pt-BR, strings externalizadas para i18n, BRL, fuso por unidade (D-31).                                                          | Deve       |
| RNF-USA-07 | Tema claro e escuro.                                                                                                            | Pode       |
| RNF-USA-08 | Uso basico offline no app: leitura da agenda e consultas ja carregadas.                                                         | Poderia    |

### 8.6 Observabilidade

| ID         | Requisito                                                                                                                      | Prioridade |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------ | ---------- |
| RNF-OBS-01 | Log estruturado, trace e metricas via OpenTelemetry. Correlation id ponta a ponta.                                             | Deve       |
| RNF-OBS-02 | Health checks (liveness/readiness) para app, banco, Redis e integracoes.                                                       | Deve       |
| RNF-OBS-03 | Alerta para: erro 5xx acima de 1%, fila de outbox parada, webhook de pagamento falhando, sync de calendario atrasado > 15 min. | Deve       |

### 8.7 Desenvolvimento, qualidade e entrega

| ID         | Requisito                                                                                                                                                                       | Prioridade |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RNF-DEV-01 | Docker Compose com hot-reload: front (`ng serve`/Ionic), back (`dotnet watch`), PostgreSQL, Redis, Mailpit (e-mail), Azurite (blob).                                            | Deve       |
| RNF-DEV-02 | Dependencias NuGet e npm restauradas no host e no container; lockfiles commitados; sem volume anonimo escondendo `node_modules`; `global.json` e `.nvmrc` fixam versoes (D-35). | Deve       |
| RNF-DEV-03 | Um comando sobe o ambiente (`docker compose up`) e um comando prepara o host (`npm ci` + `dotnet restore`).                                                                     | Deve       |
| RNF-DEV-04 | Seed de dados de desenvolvimento: 1 organizacao, 2 unidades, usuarios de cada papel, servicos odonto. Nunca dado real.                                                          | Deve       |
| RNF-DEV-05 | TDD. Cobertura minima de 80% em dominio e aplicacao. Testes de integracao com PostgreSQL real (Testcontainers).                                                                 | Deve       |
| RNF-DEV-06 | E2E dos fluxos UC-01, UC-03, UC-05 e UC-08 (Playwright) em viewport mobile e desktop.                                                                                           | Deve       |
| RNF-DEV-07 | CI: lint, formatacao, testes, build front e back, `openspec validate --all --strict`, scan de seguranca. Merge bloqueado se falhar.                                             | Deve       |
| RNF-DEV-08 | Prettier no pre-push com commit automatico das correcoes (`.githooks/pre-push`).                                                                                                | Deve       |
| RNF-DEV-09 | Trunk-based, PR curta, Conventional Commits (D-34).                                                                                                                             | Deve       |
| RNF-DEV-10 | Build Android e iOS via Capacitor reproduzivel na CI.                                                                                                                           | Deve       |
| RNF-DEV-11 | Publicacao nas lojas (Play Store, App Store).                                                                                                                                   | Pode       |

### 8.8 Conformidade setorial

| ID         | Requisito                                                                                                                             | Prioridade |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| RNF-REG-01 | Prontuario segue exigencias do CFO para prontuario eletronico: identificacao do profissional, data/hora, integridade, guarda 20 anos. | Deve       |
| RNF-REG-02 | Certificacao SBIS/CFM do sistema de registro eletronico de saude.                                                                     | Poderia    |
| RNF-REG-03 | Assinatura ICP-Brasil para dispensar prontuario em papel.                                                                             | Pode       |

## 9. Fora do MVP (registro)

Billing do SaaS (RF-ORG-08). Paciente global (RF-PAC-16). Segunda especialidade implementada (so o ponto de extensao RF-ODO-10). Telemedicina. Estoque e compras. Folha e comissao de clinicos. Financeiro completo (contas a pagar/receber, DRE). Integracao com laboratorio de protese. Chat paciente-clinica.

## 10. Pendencias para validacao com o time

| ID   | Pendencia                                                                                              | Sugestao                                              |
| ---- | ------------------------------------------------------------------------------------------------------ | ----------------------------------------------------- |
| P-01 | Provedor de WhatsApp (D-37), e-mail (D-39), arquivos (D-40)                                            | Validar custo; propostas registradas                  |
| P-02 | Validacao juridica: prazo de retencao, base legal, termos, RIPD, contrato de operador com organizacoes | Consultar advogado de saude/LGPD antes do lancamento  |
| P-03 | Asaas: modelo de subconta (por organizacao ou por unidade) e taxa de plataforma                        | Comecar por organizacao; unidade opcional             |
| P-04 | Limites padrao das politicas (X horas, P%, R%, N faltas em M meses)                                    | Padrao 24 h, 50%, 100%, 3 faltas em 6 meses; editavel |
| P-05 | Formulario padrao de anamnese odontologica                                                             | Validar com dentista parceiro na etapa de UX research |
| P-06 | Licenca comercial AutoMapper antes da producao                                                         | Orcar; alternativa Mapperly registrada                |
| P-07 | Validar decisoes propostas D-37, D-39, D-40                                                            | Fechar no bootstrap                                   |
| P-09 | Confirmar com Asaas tokenizacao de debito e limites de estorno                                         | Documentacao do gateway                               |
| P-08 | Volume esperado (organizacoes, unidades, consultas/mes) para dimensionar RNF-DES-01                    | Levantar com primeiros clientes                       |

## 11. Rastreabilidade

Matriz RF -> change OpenSpec -> PR mantida aqui conforme changes forem criadas.

| Requisito                  | Change                                 | Status                                                                        |
| -------------------------- | -------------------------------------- | ----------------------------------------------------------------------------- |
| RNF-USA-01..04, RNF-USA-07 | add-ux-research-mvp (arquivada, PR #6) | Base documental (docs/ux, docs/wireframes); prova em tela nas changes de tela |
