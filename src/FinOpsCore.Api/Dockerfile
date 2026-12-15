FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props FinOpsCore.sln ./
COPY src/FinOpsCore.Domain/FinOpsCore.Domain.csproj src/FinOpsCore.Domain/
COPY src/FinOpsCore.Application/FinOpsCore.Application.csproj src/FinOpsCore.Application/
COPY src/FinOpsCore.Infrastructure/FinOpsCore.Infrastructure.csproj src/FinOpsCore.Infrastructure/
COPY src/FinOpsCore.Api/FinOpsCore.Api.csproj src/FinOpsCore.Api/

RUN dotnet restore src/FinOpsCore.Api/FinOpsCore.Api.csproj

COPY src/ src/
RUN dotnet publish src/FinOpsCore.Api/FinOpsCore.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/* \
 && groupadd --system appgroup && useradd --system --gid appgroup --create-home appuser
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD curl -fsS http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "FinOpsCore.Api.dll"]
