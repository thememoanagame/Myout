# syntax=docker/dockerfile:1

ARG DOTNET_SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:11.0.100
ARG DOTNET_ASPNET_IMAGE=mcr.microsoft.com/dotnet/aspnet:11.0.0

FROM ${DOTNET_SDK_IMAGE} AS build
WORKDIR /src

COPY global.json ./
COPY src/Myout/Myout.csproj src/Myout/
RUN dotnet restore src/Myout/Myout.csproj -p:RuntimeIdentifier=linux-x64 -p:SelfContained=false

COPY src/Myout/ src/Myout/
RUN dotnet publish src/Myout/Myout.csproj \
    -c Release \
    -r linux-x64 \
    --self-contained false \
    -o /app/publish

FROM ${DOTNET_SDK_IMAGE} AS tools
ARG YTDLP_VERSION=2026.11.23
ARG YTDLP_SHA256=249ddb058234276bc449b9cd9492aad9f133bda5923c61a9e39983ae114ef17d
ARG DENO_VERSION=2.9.8
ARG DENO_SHA256=e890975bc2549807bbcc0b584ffafda72cc7c93349dd99c80483dd784f6c4609

RUN export DEBIAN_FRONTEND=noninteractive \
    && apt-get update \
    && apt-get install -y --no-install-recommends unzip \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /tools \
    && curl -fsSL "https://github.com/yt-dlp/yt-dlp/releases/download/${YTDLP_VERSION}/yt-dlp_linux" -o /tools/yt-dlp \
    && echo "${YTDLP_SHA256}  /tools/yt-dlp" | sha256sum -c - \
    && chmod 0755 /tools/yt-dlp \
    && curl -fsSL "https://github.com/denoland/deno/releases/download/v${DENO_VERSION}/deno-x86_64-unknown-linux-gnu.zip" -o /tmp/deno.zip \
    && echo "${DENO_SHA256}  /tmp/deno.zip" | sha256sum -c - \
    && unzip -q /tmp/deno.zip deno -d /tools \
    && rm -f /tmp/deno.zip \
    && chmod 0755 /tools/deno

FROM ${DOTNET_ASPNET_IMAGE} AS runtime
WORKDIR /app

RUN groupadd --gid 10001 myout \
    && useradd --uid 10001 --gid 10001 --create-home --home-dir /home/myout --shell /usr/sbin/nologin myout \
    && mkdir -p /var/lib/myout/artifacts \
    && chown -R myout:myout /var/lib/myout \
    && chmod 0700 /var/lib/myout/artifacts

COPY --from=tools /tools/yt-dlp /usr/local/bin/yt-dlp
COPY --from=tools /tools/deno /usr/local/bin/deno
COPY --from=build /app/publish/ /app/

RUN chmod 0755 /app/ffmpeg /app/ffprobe \
    && test -f /app/wwwroot/_framework/blazor.web.js

ENV ASPNETCORE_HTTP_PORTS= \
    ASPNETCORE_URLS=http://+:4200

EXPOSE 4200

USER myout

ENTRYPOINT ["dotnet", "Myout.dll"]
