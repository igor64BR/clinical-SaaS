# Design

- Chave do lock: `hashtextextended('scheduling.appointments:' || tenant || ':' || clinico, 0)`. Escopo de transacao (`xact`): solta no commit/rollback, sem vazamento no pool.
- Clinicos vem do ChangeTracker (consultas Added/Modified), ordenados por id: varios locks sempre na mesma ordem.
- Lock serializa so o mesmo clinico; clinicos diferentes seguem em paralelo.
- Alternativa descartada: isolamento SERIALIZABLE (troca 40P01 por 40001, segue precisando retry e afeta leituras).
