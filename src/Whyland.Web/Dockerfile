FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

USER root

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# Both upload trees exist before the volume is mounted, so a named volume inherits them and the
# storage health probe finds a writable directory instead of "does not exist" on the first run.
RUN mkdir -p /app/wwwroot/uploads/images /app/wwwroot/uploads/media \
    && chown -R app:app /app/wwwroot/uploads \
    && chmod 755 /app/wwwroot/uploads

WORKDIR /app
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

USER app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG configuration=Release
WORKDIR /src

COPY ["src/Whyland.Shared/Whyland.Shared.csproj", "src/Whyland.Shared/"]
COPY ["src/Whyland.Domain/Whyland.Domain.csproj", "src/Whyland.Domain/"]
COPY ["src/Whyland.Application/Whyland.Application.csproj", "src/Whyland.Application/"]
COPY ["src/Whyland.Sms.Provider/Whyland.Sms.Provider.csproj", "src/Whyland.Sms.Provider/"]
COPY ["src/Whyland.Infrastructure/Whyland.Infrastructure.csproj", "src/Whyland.Infrastructure/"]
COPY ["src/Whyland.Web/Whyland.Web.csproj", "src/Whyland.Web/"]
RUN dotnet restore "src/Whyland.Web/Whyland.Web.csproj"

COPY . .

RUN dotnet publish "src/Whyland.Web/Whyland.Web.csproj" --no-restore -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads \
    && chown -R app:app /app/wwwroot/uploads
ENTRYPOINT ["dotnet", "Whyland.Web.dll"]
