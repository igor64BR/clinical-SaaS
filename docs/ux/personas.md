# Proto-personas

Uma por papel (secao 3 de `requisitos-mvp.md`). `[H]` = hipotese sem pesquisa, validar apos o MVP (D-61). Demais fatos citam requisito ou decisao.

## Paciente: Camila, 34

- Contexto `[H]`: trabalha em horario comercial, agenda pelo celular no intervalo ou a noite. Android de entrada, 4G instavel.
- Objetivo: marcar dentista sem ligar, ver valor antes de pagar, cancelar sem atrito.
- Dores `[H]`: telefone da clinica ocupado; nao sabe se o horario e real; medo de perder o dinheiro ao cancelar.
- Necessidades com origem: autoagendamento (RF-AGE-08), horario so livre de verdade (RN-05), valor do estorno antes de confirmar (UC-03), Pix e cartao (RF-PAG-02), agendar em <= 6 toques apos escolher o servico (RNF-USA-05).
- Variante: responsavel legal que agenda para filho (RF-PAC-03). `[H]` agenda varios dependentes no mesmo dia.
- Uso: mobile quase sempre `[H]`.

## Secretario: Rogerio, 41

- Contexto `[H]`: recepcao de clinica com 2 a 4 dentistas. Atende telefone, WhatsApp e balcao ao mesmo tempo. Desktop na recepcao, celular proprio fora dela.
- Objetivo: marcar e remarcar rapido com o paciente na linha; saber quem chegou e quem falta.
- Dores `[H]`: interrompido o tempo todo; digitar CPF inteiro com paciente esperando; conflito com agenda do Google do dentista.
- Necessidades com origem: busca unica por nome, CPF ou telefone (RF-PAC-08), cadastro rapido sem conta (RF-PAC-02), agendar em nome do paciente (RF-AGE-10), pagamento no balcao ou link (UC-02), alerta de conflito externo (RF-AGE-06).
- Limite: nunca le conteudo clinico (D-11). Ve valor e status de plano, nao o conteudo.
- Uso: desktop na recepcao, mobile igual ou melhor (RNF-USA-02).

## Clinico: Dra. Helena, 38, cirurgia-dentista

- Contexto `[H]`: atende 8 a 12 pacientes por dia em 1 ou 2 unidades. Luvas na mao durante o exame; registra entre pacientes ou ao fim do dia.
- Objetivo: abrir o paciente do horario e registrar rapido o que fez.
- Dores `[H]`: sistemas com formulario longo; alerta de alergia escondido; digitar no celular com luva.
- Necessidades com origem: alertas clinicos no topo (RF-PRO-03), anamnese opcional (RF-PRO-01), odontograma (RF-ODO-01/02), evolucao append-only com adendo (RF-PRO-05), marcar realizada (RF-AGE-14). MFA obrigatorio (RF-IAM-09).
- Uso `[H]`: tablet ou desktop no consultorio; celular para conferir agenda.

## Admin: Marcos, 52, dono de rede com 3 unidades

- Contexto `[H]`: dentista que tambem administra. Olha indicadores semanalmente.
- Objetivo: configurar unidades, politicas e equipe; acompanhar desempenho.
- Dores `[H]`: nao quer configuracao tecnica; quer comparativo simples entre unidades.
- Necessidades com origem: politicas por unidade (RF-ORG-03), convites (RF-IAM-07), validar CRO (RF-IAM-14), dashboard (UC-09).
- Limite: dado clinico so anonimizado, salvo quando atua com papel clinico ativo (secao 3, D-11).
- Uso `[H]`: desktop.

## Super admin: Equipe da plataforma

- Contexto: time interno do SaaS. Cria organizacoes manualmente (D-04).
- Objetivo: criar e suspender tenant, dar suporte com auditoria.
- Necessidades com origem: criar organizacao (RF-ORG-01), suspender (RF-ORG-04), leitura de cadastro com motivo (RF-AUD-04).
- Limite: nunca acumula papel clinico (D-43). Nunca le dado clinico identificado.
- Uso: desktop.

## Hipoteses a validar apos o MVP

| ID   | Hipotese                                                    | Como validar                       |
| ---- | ----------------------------------------------------------- | ---------------------------------- |
| H-01 | Paciente agenda pelo celular na maior parte das vezes       | Analytics de dispositivo           |
| H-02 | Secretario prefere buscar por telefone a buscar por CPF     | Log de termo de busca (sem valor)  |
| H-03 | Clinico registra evolucao depois da consulta, nao durante   | Hora da evolucao x fim da consulta |
| H-04 | Medo de perder dinheiro e a maior barreira do cancelamento  | Entrevista + taxa de abandono      |
| H-05 | Admin usa desktop para configurar e mobile so para consulta | Analytics de dispositivo por papel |
