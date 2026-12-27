## 1. Banco

- [x] 1.1 Migration Platform: funcoes de agregacao + policy `dead_scan` + GRANT EXECUTE para `clinical_platform`

## 2. API

- [x] 2.1 `GET /api/platform/indicators` com validacao de periodo, org e k<5
- [x] 2.2 OpenAPI + cliente TS regenerados

## 3. Testes

- [x] 3.1 Integracao: metricas, k<5 (4 e 5 pacientes), recorte por org (org B nao entra no recorte de A), 403 para equipe/paciente, 404 org, 400 periodo
- [x] 3.2 Role de plataforma continua sem acesso a `notifications`/dado clinico
- [x] 3.3 CI verde
