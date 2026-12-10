# Etapa 1: Compilación y publicación (Backend + Frontend)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar configuración NuGet y archivo de proyecto para cachear restore
COPY ["Backend/Rever/rever/nuget.config", "Backend/Rever/rever/"]
COPY ["Backend/Rever/rever/rever.csproj", "Backend/Rever/rever/"]
RUN dotnet restore "Backend/Rever/rever/rever.csproj"

# Copiar únicamente el código necesario del Backend y Frontend
COPY ["Backend/Rever/rever/", "Backend/Rever/rever/"]
COPY ["Frontend/", "Frontend/"]

RUN dotnet publish "Backend/Rever/rever/rever.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Etapa 2: Imagen final ligera de ejecución
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=build /app/publish .

EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "rever.dll"]
