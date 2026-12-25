## 1. Testes (vermelho)

- [x] 1.1 Grants: `clinical_platform` sem coluna secreta de `users`, sem tabelas fora das visoes, le as visoes
- [x] 1.2 Isolamento A x B no suporte (POST com corpo)
- [x] 1.3 Auditoria fail-closed (falha ao gravar -> 5xx, sem dado)
- [x] 1.4 401 de org suspensa auditado
- [x] 1.5 Motivo fora de URL e de log

## 2. Back

- [x] 2.1 Migration `HardenPlatformRoleGrants`
- [x] 2.2 `POST support` com corpo; remover `GET`
- [x] 2.3 Middleware com buffer e fail-closed
- [x] 2.4 Ordem de middleware (401 auditado)

## 3. Front

- [x] 3.1 Regenerar cliente da API

## 4. Entrega

- [x] 4.1 CI verde
