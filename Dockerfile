FROM node:22-alpine AS web-build
WORKDIR /src/client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS publish
WORKDIR /src
COPY src/BarberOS.Api/ src/BarberOS.Api/
COPY --from=web-build /src/client/dist/ src/BarberOS.Api/wwwroot/
RUN dotnet publish src/BarberOS.Api/BarberOS.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends tzdata curl \
    && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=publish /app/publish/ ./
ENTRYPOINT ["dotnet", "BarberOS.Api.dll"]
