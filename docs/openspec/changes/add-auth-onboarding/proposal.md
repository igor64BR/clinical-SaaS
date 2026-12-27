# Proposta: recuperação de senha e convite de equipe

## Por quê

RF-IAM-04 (recuperação de senha, link único, 30 min) e RF-IAM-07 (convite por e-mail, 7 dias) estão em "Deve" e sem API. Hoje conta nova só nasce no seed. Sem convite, clínica não monta equipe. Sem recuperação, senha esquecida trava o usuário.

## O que muda (back-end; telas vêm em PR seguinte)

1. **Recuperação de senha.** `POST /api/auth/password/forgot {email}` sempre 202 neutro. `POST /api/auth/password/reset {token,newPassword}` troca a senha, gasta o token, revoga todos os refresh tokens do usuário. Token 32 bytes, 30 min, uso único, só hash SHA-256 no banco (`identity.password_reset_tokens`).
2. **Convites.** Tabela `identity.invitations` (tenant, RLS). Admin: `POST/GET /api/invitations`, `POST /api/invitations/{id}/resend`, `POST /api/invitations/{id}/revoke`. Anônimo: `GET /api/invitations/accept/{token}` (prévia) e `POST /api/invitations/accept`. Validade 7 dias. Permissão nova `invitations.manage`, só admin.
3. **E-mails.** Recuperação por envio em segundo plano (sem tenant). Convite pela outbox do tenant.
4. **Seed.** Dois convites pendentes para as unidades do `admin@test.com`.

## Fora do escopo

Telas (Esqueci minha senha, Redefinir senha, Convites, Aceitar convite). Troca de senha logado. Convite de super admin ou paciente. Arquivar a change.

## Riscos e decisões

- Rotas ficam em `/api/...` (convenção do repo), sem `/v1`.
- Conta existente aceita convite sem trocar senha: o convite chega no e-mail da conta, quem lê o e-mail prova posse. Senha nunca é sobrescrita.
- Conta nova ganha INSERT em `identity.users` para `clinical_app`. Antes só SELECT/UPDATE.
- Token de convite leva o tenant no prefixo (não secreto). O aceite anônimo liga o tenant antes de ler e a RLS continua valendo. Sem SECURITY DEFINER, sem `clinical_platform`.
- Recuperação: fila em memória. Reinício do processo perde e-mail pendente; usuário pede de novo. Aceito (30 min, rate limit).
