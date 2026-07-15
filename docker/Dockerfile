# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["Directory.Build.props", "./"]
COPY [".editorconfig", "./"]
COPY ["src/ShortUrl.Api/ShortUrl.Api.csproj", "src/ShortUrl.Api/"]
COPY ["src/ShortUrl.Core/ShortUrl.Core.csproj", "src/ShortUrl.Core/"]
COPY ["src/ShortUrl.Infrastructure/ShortUrl.Infrastructure.csproj", "src/ShortUrl.Infrastructure/"]
COPY ["src/ShortUrl.Contracts/ShortUrl.Contracts.csproj", "src/ShortUrl.Contracts/"]

# Restore dependencies (solo i progetti necessari)
RUN dotnet restore "src/ShortUrl.Api/ShortUrl.Api.csproj"

# Copy source code
COPY ["src/", "src/"]

# Build
WORKDIR "/src/src/ShortUrl.Api"
RUN dotnet build "ShortUrl.Api.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "ShortUrl.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install curl for healthcheck
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Create non-root user
RUN groupadd -r appuser && useradd -r -g appuser appuser

# Copy published app
COPY --from=publish /app/publish .

# Create logs and data directories (data holds the SQLite file when Database:Provider=Sqlite)
RUN mkdir -p /app/logs /app/data && chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Entry point
ENTRYPOINT ["dotnet", "ShortUrl.Api.dll"]