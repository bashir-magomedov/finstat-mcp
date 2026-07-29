# The single deployment artifact: built identically by local `docker build` and the
# Azure DevOps pipeline, then hosted on Azure Container Apps (ADR-0006, ADR-0007).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/FinStat.Mcp/FinStat.Mcp.csproj src/FinStat.Mcp/
RUN dotnet restore src/FinStat.Mcp/FinStat.Mcp.csproj
COPY src/ src/
RUN dotnet publish src/FinStat.Mcp/FinStat.Mcp.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "FinStat.Mcp.dll"]
