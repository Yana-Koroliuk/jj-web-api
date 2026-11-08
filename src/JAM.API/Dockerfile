FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER app
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/JAM.API/JAM.API.csproj", "src/JAM.API/"]
COPY ["src/JAM.Infrastructure/JAM.Infrastructure.csproj", "src/JAM.Infrastructure/"]
COPY ["src/JAM.Domain/JAM.Domain.csproj", "src/JAM.Domain/"]
COPY ["src/JAM.Application/JAM.Application.csproj", "src/JAM.Application/"]
RUN dotnet restore "./src/JAM.API/JAM.API.csproj"
COPY . .
WORKDIR "/src/src/JAM.API"
RUN dotnet build "./JAM.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./JAM.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "JAM.API.dll"]
