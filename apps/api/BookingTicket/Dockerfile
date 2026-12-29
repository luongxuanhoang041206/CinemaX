# ==========================================
# Stage 1: Build
# ==========================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project files trước để tận dụng Docker layer cache
COPY ["BookingTicket.csproj", "./"]

COPY ["src/BookingTicket.Application/BookingTicket.Application.csproj", "src/BookingTicket.Application/"]
COPY ["src/BookingTicket.Domain/BookingTicket.Domain.csproj", "src/BookingTicket.Domain/"]
COPY ["src/BookingTicket.Infrastructure/BookingTicket.Infrastructure.csproj", "src/BookingTicket.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "BookingTicket.csproj"

# Copy source code
COPY . .

# Publish application
RUN dotnet publish "BookingTicket.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore

# ==========================================
# Stage 2: Runtime
# ==========================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# Install curl for the database healthcheck
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

COPY --from=build /app/publish .

# Keep Data Protection keys writable by the non-root runtime user
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown -R $APP_UID /home/app/.aspnet

USER $APP_UID

ENTRYPOINT ["dotnet", "BookingTicket.dll"]
