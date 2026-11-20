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

RUN dotnet tool install --global dotnet-ef
ENV PATH="$PATH:/root/.dotnet/tools"

RUN dotnet ef migrations bundle \
    --project "../JAM.Infrastructure/JAM.Infrastructure.csproj" \
    --startup-project "./JAM.API.csproj" \
    --configuration $BUILD_CONFIGURATION \
    --self-contained \
    -r linux-x64 \
    -o /app/build/efbundle

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./JAM.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false
RUN cp /app/build/efbundle /app/publish/efbundle

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

USER root
RUN chmod +x ./efbundle
USER app

ENTRYPOINT ["dotnet", "JAM.API.dll"]
