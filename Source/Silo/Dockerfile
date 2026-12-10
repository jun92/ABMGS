# syntax=docker/dockerfile:1.7

# Stage 1: Build flatc matching the FlatBuffers NuGet package version in Package.Packets.csproj
# (Falls back to latest GitHub release if not found or when --build-arg FLATC_VERSION=latest is passed)
FROM debian:bookworm-slim AS flatc-builder
ARG FLATC_VERSION=""
RUN apt-get update && apt-get install -y --no-install-recommends \
        ca-certificates curl cmake g++ make \
    && rm -rf /var/lib/apt/lists/*
COPY Package.Packets/Package.Packets.csproj /tmp/Package.Packets.csproj
WORKDIR /tmp/flatbuffers
RUN set -eu; \
    VERSION="${FLATC_VERSION:-$(grep -iE 'Include="[^"]*FlatBuffers"' /tmp/Package.Packets.csproj | sed -nE 's/.*Version="([^"]+)".*/\1/p' | head -n1)}"; \
    if [ -z "${VERSION}" ] || [ "${VERSION}" = "latest" ]; then \
        VERSION="$(curl -fsSL https://api.github.com/repos/google/flatbuffers/releases/latest | sed -nE 's/.*"tag_name": *"v?([^"]+)".*/\1/p' | head -n1)"; \
    fi; \
    echo "Building flatc v${VERSION}..."; \
    curl -fsSL "https://github.com/google/flatbuffers/archive/refs/tags/v${VERSION}.tar.gz" \
        | tar -xz --strip-components=1; \
    cmake -G "Unix Makefiles" \
        -DCMAKE_BUILD_TYPE=Release \
        -DFLATBUFFERS_BUILD_TESTS=OFF \
        -DFLATBUFFERS_BUILD_FLATLIB=OFF \
        -DFLATBUFFERS_BUILD_GRPCTEST=OFF \
        .; \
    make -j"$(nproc)" flatc

# Stage 2: Restore & Publish Silo
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY --from=flatc-builder /tmp/flatbuffers/flatc /usr/local/bin/flatc

COPY global.json ./
COPY Package.Packets/Package.Packets.csproj Package.Packets/
COPY Package/Package.csproj Package/
COPY Silo.TttGame.Packets/Silo.TttGame.Packets.csproj Silo.TttGame.Packets/
COPY Silo.TttGame/Silo.TttGame.csproj Silo.TttGame/
COPY Silo/Silo.csproj Silo/

RUN dotnet restore Silo/Silo.csproj

COPY Package.Packets/ Package.Packets/
COPY Package/ Package/
COPY Silo.TttGame.Packets/ Silo.TttGame.Packets/
COPY Silo.TttGame/ Silo.TttGame/
COPY Silo/ Silo/

RUN dotnet publish Silo/Silo.csproj -c Release --no-restore -o /app/publish

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080 11111 30000
ENTRYPOINT ["dotnet", "Silo.dll"]
