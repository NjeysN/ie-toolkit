# Build from the repository root: docker build -f src/IEToolkit.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/IEToolkit.Core/ src/IEToolkit.Core/
COPY src/IEToolkit.Api/ src/IEToolkit.Api/
RUN dotnet publish src/IEToolkit.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Hosts like Render pass the port in $PORT.
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet IEToolkit.Api.dll"]
