FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["SwiftSeat.API/SwiftSeat.API.csproj", "SwiftSeat.API/"]
COPY ["SwiftSeat.Contracts/SwiftSeat.Contracts.csproj", "SwiftSeat.Contracts/"]
COPY ["SwiftSeat.Data/SwiftSeat.Data.csproj", "SwiftSeat.Data/"]

RUN dotnet restore "SwiftSeat.API/SwiftSeat.API.csproj"

COPY . .
WORKDIR "/src/SwiftSeat.API"

RUN dotnet build "SwiftSeat.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release

RUN dotnet publish "SwiftSeat.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SwiftSeat.API.dll"]