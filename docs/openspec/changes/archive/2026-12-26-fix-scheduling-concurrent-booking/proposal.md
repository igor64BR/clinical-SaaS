# fix-scheduling-concurrent-booking

## Por que

CI da PR #65 falhou em `Concurrent_overlapping_bookings_never_overlap_in_the_database`: 7 de 8 reservas concorrentes responderam 500. Causa raiz (log do job 159124304737): `40P01 deadlock detected ... while checking exclusion constraint` em `appointments`. Inserts concorrentes que se sobrepoem esperam uns pelos outros na checagem da constraint GiST e o Postgres mata vitimas em ciclo. O retry da PR #43 (5 tentativas, 10-50 ms) esgota sob contencao e o 40P01 vira 500.

## O que muda

- Gravacao de consulta (criar, remarcar, transicoes) roda numa transacao que pega antes `pg_advisory_xact_lock` por clinico (tenant + clinico, em ordem fixa). Reservas do mesmo clinico ficam em fila; sem espera cruzada na constraint, sem deadlock.
- Constraint de exclusao segue como guarda real (409 `slot_taken`). Retry de 40P01 fica como defesa.
- Spec `scheduling`: corrida com N pedidos nunca responde 500.

## Impacto

- Back apenas (modulo Scheduling). Sem migration, sem contrato novo.
