# Stage 1: Runtime base
FROM mcr.microsoft.com/dotnet/aspnet:6.0-jammy AS base
WORKDIR /app
EXPOSE 80

# Stage 2: Build
FROM mcr.microsoft.com/dotnet/sdk:6.0-jammy AS build
WORKDIR /src

COPY . .
RUN dotnet restore Server.csproj
RUN dotnet publish Server.csproj -c Release -o /app/publish

# Stage 3: Final
FROM base AS final
WORKDIR /app

COPY --from=build /app/publish .

# Install ffmpeg, yt-dlp and deno
RUN apt-get update \
 && apt-get install -y --no-install-recommends \
      ffmpeg \
      ca-certificates \
      curl \
      unzip \
      python3 \
 && curl --retry 5 --retry-delay 3 -L \
      https://github.com/yt-dlp/yt-dlp/releases/download/2025.10.22/yt-dlp \
      -o /usr/local/bin/yt-dlp \
 && chmod +x /usr/local/bin/yt-dlp \
 && curl --retry 5 --retry-delay 3 -fsSL \
      https://github.com/denoland/deno/releases/download/v2.0.6/deno-x86_64-unknown-linux-gnu.zip \
      -o /tmp/deno.zip \
 && unzip /tmp/deno.zip -d /usr/local/bin/ \
 && chmod +x /usr/local/bin/deno \
 && rm /tmp/deno.zip \
 && apt-get clean \
 && rm -rf /var/lib/apt/lists/* \
 && python3 --version \
 && yt-dlp --version \
 && ffmpeg -version | head -n 1 \
 && deno --version

ENTRYPOINT ["dotnet", "Server.dll"]