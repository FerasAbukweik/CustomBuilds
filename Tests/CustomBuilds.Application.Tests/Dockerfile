FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Tests/CustomBuilds.Application.Tests/CustomBuilds.Application.Tests.csproj", "Tests/CustomBuilds.Application.Tests/"]
COPY ["Core/CustomBuilds.Application/CustomBuilds.Application.csproj", "Core/CustomBuilds.Application/"]
COPY ["Core/CustomBuilds.Domain/CustomBuilds.Domain.csproj", "Core/CustomBuilds.Domain/"]
COPY ["API/CustomBuilds.Api/CustomBuilds.Api.csproj", "API/CustomBuilds.Api/"]
COPY ["Infrastructure/CustomBuilds.Infrastructure/CustomBuilds.Infrastructure.csproj", "Infrastructure/CustomBuilds.Infrastructure/"]
COPY ["Infrastructure/CustomBuilds.Persistence/CustomBuilds.Persistence.csproj", "Infrastructure/CustomBuilds.Persistence/"]
COPY ["Infrastructure/CustomBuilds.Security/CustomBuilds.Security.csproj", "Infrastructure/CustomBuilds.Security/"]
RUN dotnet restore "Tests/CustomBuilds.Application.Tests/CustomBuilds.Application.Tests.csproj"
COPY . .
WORKDIR "/src/Tests/CustomBuilds.Application.Tests"
RUN dotnet build "./CustomBuilds.Application.Tests.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./CustomBuilds.Application.Tests.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "CustomBuilds.Application.Tests.dll"]
