FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src
COPY src/dotnet/EyfReform.Web/EyfReform.Web.csproj src/dotnet/EyfReform.Web/
RUN dotnet restore src/dotnet/EyfReform.Web/EyfReform.Web.csproj
COPY src/dotnet/EyfReform.Web/ src/dotnet/EyfReform.Web/
RUN dotnet publish src/dotnet/EyfReform.Web/EyfReform.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS app
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "EyfReform.Web.dll"]

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS dev
WORKDIR /workspace
ENV ASPNETCORE_URLS=http://+:8080
CMD ["dotnet", "watch", "--project", "src/dotnet/EyfReform.Web/EyfReform.Web.csproj", "run", "--urls", "http://0.0.0.0:8080"]

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS test
WORKDIR /workspace
CMD ["dotnet", "test", "src/dotnet/EyfReform.Web.Tests/EyfReform.Web.Tests.csproj"]
