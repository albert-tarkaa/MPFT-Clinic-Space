# API image. Build context is the repository root:  docker build -f src/ClinicSpace.Api/Dockerfile .
# The .NET SDK is only in the build stage; the final image has just the runtime.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Copy the project file alone first: the slow restore layer is cached until the dependencies change.
COPY src/ClinicSpace.Api/ClinicSpace.Api.csproj src/ClinicSpace.Api/
RUN dotnet restore src/ClinicSpace.Api/ClinicSpace.Api.csproj
COPY src/ClinicSpace.Api src/ClinicSpace.Api
RUN dotnet publish src/ClinicSpace.Api/ClinicSpace.Api.csproj -c Release -o /app --no-restore

# Run the tests inside Docker too, so nobody needs a local .NET SDK:
#   docker compose --profile test run --rm api-tests
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS test
WORKDIR /src
COPY src src
COPY tests tests
RUN dotnet restore tests/ClinicSpace.Api.Tests/ClinicSpace.Api.Tests.csproj
CMD ["dotnet", "test", "tests/ClinicSpace.Api.Tests/ClinicSpace.Api.Tests.csproj", "--no-restore"]

# Runtime image. Debian-based on purpose: SqlClient needs glibc and ICU, which the Alpine image lacks.
# Runs as the image's non-root "app" user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ClinicSpace.Api.dll"]