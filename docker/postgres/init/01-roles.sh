#!/bin/sh
# Dev/test only: creates the runtime Postgres roles (D-86). The only SQL that lives outside EF migrations.
# Passwords come from the environment, never from the repository. Azure: see docs/infra/provisionamento-postgres-azure.md.
: "${CLINICAL_MIGRATOR_PASSWORD:?CLINICAL_MIGRATOR_PASSWORD is required}"
: "${CLINICAL_APP_PASSWORD:?CLINICAL_APP_PASSWORD is required}"
: "${CLINICAL_PLATFORM_PASSWORD:?CLINICAL_PLATFORM_PASSWORD is required}"

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
  -v database="$POSTGRES_DB" \
  -v migrator_password="$CLINICAL_MIGRATOR_PASSWORD" \
  -v app_password="$CLINICAL_APP_PASSWORD" \
  -v platform_password="$CLINICAL_PLATFORM_PASSWORD" <<'SQL'
-- Owner of the schemas: runs migrations. No BYPASSRLS; FORCE RLS applies to it too.
CREATE ROLE clinical_migrator LOGIN PASSWORD :'migrator_password' NOSUPERUSER NOBYPASSRLS;
GRANT CREATE ON DATABASE :"database" TO clinical_migrator;

-- Runtime role of the API. Table grants come from EF migrations.
CREATE ROLE clinical_app LOGIN PASSWORD :'app_password' NOSUPERUSER NOBYPASSRLS;

-- Super admin path: bypasses RLS, SELECT only (audited later in E5.8).
CREATE ROLE clinical_platform LOGIN PASSWORD :'platform_password' NOSUPERUSER BYPASSRLS;
SQL
