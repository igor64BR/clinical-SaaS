# Proposta: vínculo conta-paciente confirmado pelo titular

## Por quê

Achado ALTO da revisão pós-merge do PR #78. O `POST /api/patients/{id}/account-link` exige só `privacy.requests.manage` e e-mail da ficha igual ao e-mail verificado da conta. Quem tem `patients.write` (secretário) edita o e-mail da ficha. Ataque: o secretário troca o e-mail da ficha para uma conta dele, vincula e baixa o prontuário pelo export, conteúdo que ele não pode ler. Fura "Equipe MUST NOT baixar conteúdo". Também falta desvincular.

## O que muda

1. **Vínculo em duas etapas.** O POST passa a criar vínculo **pendente** (`patient_account_links` com status `pending`, token aleatório de 32 bytes guardado só como hash SHA-256, validade 72 h). Um e-mail com link de confirmação vai para o e-mail verificado da conta (módulo de notificações). Enquanto pendente, `patients.user_id` fica nulo e a conta não ganha `privacy.self` nessa ficha.
2. **Confirmação pela conta.** `POST /api/me/account-link/confirm { token }` autenticado. Só confirma se o usuário logado é a conta-alvo do token e o token é válido. Grava `user_id` na ficha e audita. Token errado, expirado ou de outra conta: 404 sem detalhe.
3. **E-mail da ficha travado.** Com vínculo pendente ou ativo, `PUT /api/patients/{id}` que muda o e-mail dá 409. Para trocar, desvincula antes.
4. **Desvincular.** `DELETE /api/patients/{id}/account-link` (`privacy.requests.manage`) remove o vínculo ativo ou pendente, invalida o token e audita. O titular também pode desvincular: `DELETE /api/me/account-link`.
5. **Reenvio.** Novo POST com vínculo pendente substitui o token anterior.

## Fora do escopo

Telas (entram na E5.8c front). Migração de vínculos existentes: os já ativos ficam ativos (base só de dev/seed, sem produção).

## Riscos

Entrega de e-mail no dev usa o sink de notificações já existente. Alternativa descartada: aceite no login sem token, porque o login não prova posse do e-mail da ficha.
