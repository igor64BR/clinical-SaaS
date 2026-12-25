## 1. Base

- [x] 1.1 Teste RED: nav platform (abas, home `plataforma`, permissao por destino, sem seletor/sino)
- [x] 1.2 Destinos built + rotas + guards; textos `pt-BR.json`
- [x] 1.3 Utils CNPJ (mascara, digito) e slug com testes

## 2. Telas

- [x] 2.1 Painel (overview)
- [x] 2.2 Lista de organizacoes (busca, filtro, paginacao, 360 lista / 1280 tabela)
- [x] 2.3 Nova organizacao + confirmacao do convite
- [x] 2.4 Detalhe + dialogo suspender/reativar
- [x] 2.5 Acesso de suporte (motivo, banner, descarta ao sair)
- [x] 2.6 Auditoria (filtros, paginacao, acao legivel)

## 3. Fechamento

- [x] 3.1 Seed com orgs realistas para prints
- [x] 3.2 E2E superadmin + equipe barrada
- [x] 3.3 Prints 360/1280 claro/escuro; acessibilidade; `openspec validate --all --strict`
- [x] 3.4 Arquivar `add-platform-admin-api`, `fix-harden-platform-admin`, `fix-atomic-platform-write-audit` e esta change

## Ajustes visão geral e auditoria (sub-branch overview-audit)

- [x] Painel: indicador de total de organizações e estado vazio
- [x] Auditoria: filtro por ator (`actorUserId`)
- [x] Auditoria: sanitização do motivo e descarte de campos fora do contrato
- [x] Testes: indicadores, filtros, loading/vazio/erro e privacidade (sem CPF, nome de paciente ou prontuário no DOM)

## Integração final

- [x] Branch atualizada com main (sem conflitos) e suíte completa rodada
- [x] E2E de privacidade: respostas de `/api/platform/*` sem chaves clínicas e nenhum nome de paciente seedado no DOM das 4 áreas (360 e 1280)
- [x] i18n: sem string fixa nos templates; chaves pt-BR usadas preenchidas; rótulo do slug no detalhe passa a "Endereço da organização"
- [x] Seed: nome de organização sem "and" (pt-BR)
- [x] Prints finais das 4 áreas (360/1280, claro/escuro) enviados
