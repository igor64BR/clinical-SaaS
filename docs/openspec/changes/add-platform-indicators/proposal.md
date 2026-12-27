# Proposta: indicadores do super admin (RF-IND-04 parte super admin, RF-IND-08)

## Por quê

Super admin so ve `/api/platform/overview` (contagens do mes corrente, sem periodo, sem recorte por organizacao, sem falhas de integracao). RF-IND-04 e RF-IND-08 pedem plataforma e por organizacao.

## O que muda

1. **`GET /api/platform/indicators`** (permissao `platform.organizations.read`, sem tenant). Query: `from`, `to` (datas, obrigatorias, max 366 dias), `organizationId` (opcional). Resposta: `current` + `previous` (mesmo numero de dias imediatamente antes).
2. **Metricas por periodo:** agendadas, realizadas, canceladas paciente, canceladas clinica, faltas, receita liquida (pago - estornado das realizadas), volume de pagamentos (quantidade registrada no periodo), falhas de integracao (mensagens `dead` do outbox no periodo).
3. **Retrato atual (sem periodo):** organizacoes ativas, usuarios ativos (vinculo em org ativa). Com `organizationId`: usuarios ativos da org.
4. **k<5 (RN-30, RF-IND-05):** em todo recorte (plataforma ou org), periodo com menos de 5 pacientes distintos -> metricas de consulta e receita `null` e `suppressed = true`. Pagamentos e falhas seguem (nao sao grupo de paciente). Sem identificador de paciente na resposta.
5. **Leitura entre tenants:** funcoes SQL no schema `platform`, lidas por `clinical_platform` (so SELECT/EXECUTE). Falhas do outbox via funcao `SECURITY DEFINER` que devolve so contagem (schema `notifications` segue fechado para a role).

## Fora do escopo

Ocupacao no recorte de plataforma (ver design). Tela (card de UI). Exportacao (RF-IND-07). Lista por organizacao numa chamada (uma org por vez).

## Riscos

- Consulta agregada varre `scheduling.appointments` por `starts_at` em todos os tenants. Aceito no MVP (indice `starts_at` existente por tenant; volume pequeno).
