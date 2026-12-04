# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY src/Pulse.Contracts/Pulse.Contracts.csproj src/Pulse.Contracts/
COPY src/Pulse.Web/Pulse.Web.csproj src/Pulse.Web/
RUN dotnet restore src/Pulse.Web/Pulse.Web.csproj

COPY src/Pulse.Contracts/ src/Pulse.Contracts/
COPY src/Pulse.Web/ src/Pulse.Web/
RUN dotnet publish src/Pulse.Web/Pulse.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Runtime stage (unprivileged nginx on port 8080)
FROM nginxinc/nginx-unprivileged:1.27-alpine AS runtime

COPY src/Pulse.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget --spider -q http://127.0.0.1:8080/web-healthz || exit 1
