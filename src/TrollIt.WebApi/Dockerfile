FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
ENV DataProtection__KeysPath=/var/lib/trollit/data-protection-keys
RUN mkdir -p /var/lib/trollit/data-protection-keys \
    && chown -R "$APP_UID:$APP_UID" /var/lib/trollit
VOLUME ["/var/lib/trollit/data-protection-keys"]
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/TrollIt.WebApi/TrollIt.WebApi.csproj", "src/TrollIt.WebApi/"]
RUN dotnet restore "src/TrollIt.WebApi/TrollIt.WebApi.csproj"
COPY . .
WORKDIR "/src/src/TrollIt.WebApi"
RUN dotnet build "./TrollIt.WebApi.csproj" -c "$BUILD_CONFIGURATION" -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./TrollIt.WebApi.csproj" -c "$BUILD_CONFIGURATION" -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TrollIt.WebApi.dll"]
