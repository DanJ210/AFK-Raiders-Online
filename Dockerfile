FROM node:24-alpine AS web

WORKDIR /source
COPY web/package.json web/package-lock.json ./web/
RUN npm ci --prefix web
COPY web ./web
RUN npm run build --prefix web

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server

WORKDIR /source
COPY server/AFKRaiders.Server/AFKRaiders.Server.csproj server/AFKRaiders.Server/
RUN dotnet restore server/AFKRaiders.Server/AFKRaiders.Server.csproj
COPY server server
RUN dotnet publish server/AFKRaiders.Server/AFKRaiders.Server.csproj \
    -c Release \
    -o /app \
    -p:BuildWebClient=false
COPY --from=web /source/web/dist /app/wwwroot

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app
COPY --from=server /app .
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=LiveTesting \
    LiveTesting__Enabled=true
EXPOSE 8080
ENTRYPOINT ["dotnet", "AFKRaiders.Server.dll"]
