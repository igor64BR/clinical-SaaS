## 1. Testes (vermelho)

- [x] 1.1 Falha de auditoria em suspender/criar -> 500 e nada aplicado
- [x] 1.2 Escrita com sucesso gera exatamente uma linha de auditoria
- [x] 1.3 EF sensitive-data logging desligado

## 2. Back

- [x] 2.1 Recorder transacional
- [x] 2.2 Endpoints de org com auditoria na transacao
- [x] 2.3 Middleware: sem duplicar, 500 com aviso em escrita, limite de buffer
- [x] 2.4 `EnableSensitiveDataLogging(false)`

## 3. Entrega

- [ ] 3.1 Suite back verde, PR, CI
