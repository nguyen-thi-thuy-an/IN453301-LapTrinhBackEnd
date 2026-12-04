
# syntax=docker/dockerfile:1

# Stage 1: Build API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project file and restore dependencies
COPY src/EduHub.MiniApi.csproj ./
RUN dotnet restore EduHub.MiniApi.csproj

# Copy source code and publish
COPY src/ ./
RUN dotnet publish EduHub.MiniApi.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

# Run as non-root user
USER $APP_UID

ENTRYPOINT ["dotnet", "EduHub.MiniApi.dll"]
