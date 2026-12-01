#!/bin/bash
# One-shot database initialiser. SQL Server has no "init folder" like Postgres, so we drive sqlcmd ourselves.
# Safe to run repeatedly: every step checks before it changes anything.
set -euo pipefail

# -I turns QUOTED_IDENTIFIER on, which the migration's indexes and CHECK constraints require.
run() { /opt/mssql-tools18/bin/sqlcmd -C -b -I -S db -U sa -P "$MSSQL_SA_PASSWORD" "$@"; }

echo "==> Creating database";    run -i /scripts/00-create-database.sql
echo "==> Creating app login";   run -d ClinicSpace -v APP_PASSWORD="$APP_DB_PASSWORD" -i /scripts/01-login.sql
echo "==> Applying migrations";  run -d ClinicSpace -i /scripts/migrate.sql
echo "==> Granting app rights";  run -d ClinicSpace -i /scripts/02-grants.sql
echo "==> Seeding data";         run -d ClinicSpace -i /scripts/03-seed.sql
echo "==> done"