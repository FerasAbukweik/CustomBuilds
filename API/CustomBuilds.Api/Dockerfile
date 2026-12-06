FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY Core/ Core/
COPY Infrastructure/ Infrastructure/
COPY API/ API/
RUN dotnet publish API/CustomBuilds.Api/CustomBuilds.Api.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out ./
RUN mkdir -p /app/logs && chown app:app /app/logs
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet","CustomBuilds.Api.dll"]
