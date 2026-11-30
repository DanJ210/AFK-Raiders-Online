FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app
COPY . .
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=LiveTesting \
    LiveTesting__Enabled=true
EXPOSE 8080
ENTRYPOINT ["dotnet", "AFKRaiders.Server.dll"]
