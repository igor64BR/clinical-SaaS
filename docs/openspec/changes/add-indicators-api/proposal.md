# Proposta: API de indicadores (RF-IND-01..05, RF-IND-10)

## Por quê

Modulo IND existe vazio. Admin, clinico e secretario precisam de metricas da unidade (D-25) com periodo, comparacao e filtro salvo. Tela vem no card E6.6.

## O que muda

1. **`GET /api/indicators`** (permissao nova `indicators.read`: secretario, clinico, admin). Escopo = unidade ativa do token (troca pelo seletor de unidade). Query: `period` (`week|month|quarter|semester|year|custom`), `from`/`to` (so `custom`, max 366 dias), `reference` (data dentro do periodo, padrao hoje no fuso da unidade), `clinicianUserId`, `serviceId`. Resposta: periodo atual + anterior de mesmo tamanho, cada um com metricas.
2. **Metricas (RF-IND-03):** agendadas (todas criadas para o periodo, menos expiradas), realizadas, canceladas paciente, canceladas clinica, faltas, ocupacao (minutos reservados / minutos de jornada menos bloqueios), receita (liquido pago das realizadas no periodo), ticket medio (receita / realizadas), novos pacientes (primeira consulta nao cancelada na unidade cai no periodo).
3. **Papel (RF-IND-04/10):** secretario: contagens + ocupacao, sem receita/ticket (`null`). Clinico: contagens + ocupacao da unidade; receita/ticket so dele (filtro de clinico forcado nesses dois). Admin: tudo da unidade.
4. **k-anonimato (RF-IND-05, RN-30, RN-36):** visao de admin com filtro de servico ou clinico e menos de 5 pacientes distintos no periodo -> metricas daquele periodo voltam `null` e `suppressed = true`. Vale para cada periodo (atual e anterior) separadamente.
5. **Filtro salvo (RF-IND-02):** `GET/PUT /api/indicators/preferences` por usuario + tenant. Tabela `indicators.user_preferences` com RLS ENABLE + FORCE.
6. **Contratos entre modulos:** `IAppointmentStatistics` (Scheduling.Contracts) e `IRevenueDirectory` (Payments.Contracts). IND nao toca tabela de outro modulo.

## Fora do escopo

Super admin plataforma/organizacao (RF-IND-04 parte super admin + RF-IND-08): card proprio (precisa leitura entre tenants via `clinical_platform`). Indicador clinico de prontuario/plano (RF-IND-09). Exportacao (RF-IND-07). Tela (E6.6). Varias unidades somadas numa consulta.

## Riscos

- Ocupacao aproximada: bloqueio parcial desconta so a interseccao com a jornada. Aceito.
- Consulta agregada por periodo: indices existentes em `appointments (tenant_id, unit_id, starts_at)` bastam no MVP.
