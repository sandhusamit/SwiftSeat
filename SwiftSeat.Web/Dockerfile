FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props", "."]
COPY ["SwiftSeat.Web/SwiftSeat.Web.csproj", "SwiftSeat.Web/"]
COPY ["SwiftSeat.Contracts/SwiftSeat.Contracts.csproj", "SwiftSeat.Contracts/"]

RUN dotnet restore "SwiftSeat.Web/SwiftSeat.Web.csproj"

COPY . .
WORKDIR "/src/SwiftSeat.Web"

RUN dotnet build "SwiftSeat.Web.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release

RUN dotnet publish "SwiftSeat.Web.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SwiftSeat.Web.dll"]