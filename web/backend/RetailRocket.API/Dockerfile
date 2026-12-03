FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=7228
EXPOSE 7228

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["RetailRocket.API/RetailRocket.API.csproj", "RetailRocket.API/"]
RUN dotnet restore "RetailRocket.API/RetailRocket.API.csproj"
COPY . .
WORKDIR "/src/RetailRocket.API"
RUN dotnet build "./RetailRocket.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./RetailRocket.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "RetailRocket.API.dll"]
