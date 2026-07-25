# syntax=docker/dockerfile:1

# =========================================================================
# DoktorHansen.Site — container image for k3s on Raspberry Pi 5 (arm64)
#
# The build stage runs on the BUILDER's native architecture (amd64 on the
# GitHub runner), so the heavy .NET restore/publish and the Node/Tailwind
# step are NOT emulated — they run at full speed. The app is published as
# framework-dependent, portable IL (UseAppHost=false), which the arm64
# ASP.NET runtime in the final stage executes natively. Result: fast builds,
# a small arm64 runtime image, no QEMU emulation of the compiler.
# =========================================================================

# ---------- Build stage (native / fast) ----------
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# The Tailwind MSBuild target runs `npm ci` + `npx tailwindcss`, so the build
# image needs Node.js in addition to the .NET SDK. Install Node 20 (LTS).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates gnupg \
    && mkdir -p /etc/apt/keyrings \
    && curl -fsSL https://deb.nodesource.com/gpgkey/nodesource-repo.gpg.key \
        | gpg --dearmor -o /etc/apt/keyrings/nodesource.gpg \
    && echo "deb [signed-by=/etc/apt/keyrings/nodesource.gpg] https://deb.nodesource.com/node_20.x nodistro main" \
        > /etc/apt/sources.list.d/nodesource.list \
    && apt-get update \
    && apt-get install -y --no-install-recommends nodejs \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src

# --- Restore layer: copy only project/build files first for better caching ---
COPY Directory.Build.props Directory.Build.targets ./
COPY DoktorHansen.Site/DoktorHansen.Site.csproj                 DoktorHansen.Site/
COPY Libraries/DoktorHansen.Common/DoktorHansen.Common.csproj   Libraries/DoktorHansen.Common/
COPY Libraries/DoktorHansen.WebInfra/DoktorHansen.WebInfra.csproj Libraries/DoktorHansen.WebInfra/

RUN dotnet restore DoktorHansen.Site/DoktorHansen.Site.csproj

# --- Copy the rest of the source and publish ---
# (npm ci + Tailwind build run automatically via the csproj MSBuild targets.)
COPY . .

RUN dotnet publish DoktorHansen.Site/DoktorHansen.Site.csproj \
        -c Release \
        -o /app/publish \
        --no-restore \
        /p:UseAppHost=false

# ---------- Runtime stage (arm64 target) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Production defaults. Kestrel listens on 8080 (non-privileged, matches probes).
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_gcServer=0

COPY --from=build /app/publish ./

EXPOSE 8080

# Run as the non-root user provided by the .NET base image.
USER $APP_UID

ENTRYPOINT ["dotnet", "DoktorHansen.Site.dll"]
