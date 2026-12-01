# Database initialiser image. Build context is the repository root.
# It creates the database and the app login, applies the EF Core migrations, then seeds the data,
# all as SQL scripts, so the machine running Docker needs no .NET SDK and no sqlcmd.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS migrations
WORKDIR /src
COPY .config .config
RUN dotnet tool restore
COPY src/ClinicSpace.Api src/ClinicSpace.Api
RUN dotnet restore src/ClinicSpace.Api/ClinicSpace.Api.csproj
# --idempotent: the script checks __EFMigrationsHistory itself, so running it again (every `docker compose up`)
# applies only what is missing. Generating it needs no database connection, but `dotnet ef` starts the app's
# own startup code to find the DbContext, and that code insists on a connection string and a signing key.
# These two placeholder values exist only for this one build command and never reach the final image.
RUN ConnectionStrings__Default="Server=unused" Jwt__Key="build-time-placeholder-0123456789-abcdefgh" \
    dotnet ef migrations script --idempotent --project src/ClinicSpace.Api --output /out/migrate.sql

# Same image as the database, because it already contains sqlcmd.
FROM mcr.microsoft.com/mssql/server:2022-latest
COPY db/scripts /scripts
COPY db/seed.sql /scripts/03-seed.sql
COPY --from=migrations /out/migrate.sql /scripts/migrate.sql
ENTRYPOINT ["/bin/bash", "/scripts/run-init.sh"]