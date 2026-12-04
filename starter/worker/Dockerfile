
# syntax=docker/dockerfile:1

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project file and restore dependencies.
COPY worker/EduHub.EmailWorker.csproj ./worker/
RUN dotnet restore ./worker/EduHub.EmailWorker.csproj

# Copy Worker source code.
COPY worker/ ./worker/

# Publish Worker.
RUN dotnet publish ./worker/EduHub.EmailWorker.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/runtime:10.0

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "EduHub.EmailWorker.dll"]
