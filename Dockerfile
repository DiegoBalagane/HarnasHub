# Builds the React frontend and the .NET backend into a single image — the backend serves the
# built frontend as static files (see Program.cs), so the whole app is one deployable unit with
# one URL. See docs/DEPLOYMENT.md for how this gets deployed and configured.

FROM node:22-alpine AS frontend-build
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
WORKDIR /src/backend
COPY backend/ ./
RUN dotnet publish src/HarnasHub.Api/HarnasHub.Api.csproj -c Release -o /app/publish

# Discord's voice encryption, without which it closes the connection of the recording bot. NetCord needs exactly this
# major version; the checksum makes a replaced file fail the build. It needs glibc 2.38, so the final image cannot be Alpine.
FROM node:22-alpine AS libdave
WORKDIR /libdave
RUN wget -q -O libdave.zip https://github.com/discord/libdave/releases/download/v1.3.0/cpp/libdave-Linux-X64-boringssl.zip \
	&& echo "096e2b4cb64f4c9a5551b954ff717a89db7c5fe94e901860c339dd98d6f2c15d  libdave.zip" | sha256sum -c - \
	&& unzip -q libdave.zip -d unpacked \
	&& cp "$(find unpacked -name libdave.so | head -n 1)" libdave.so

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=backend-build /app/publish ./
COPY --from=frontend-build /src/frontend/dist ./wwwroot
COPY --from=libdave /libdave/libdave.so ./

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# The non-root account the .NET images ship with; the app only writes to the temp directory and its own home.
USER $APP_UID

ENTRYPOINT ["dotnet", "HarnasHub.Api.dll"]
