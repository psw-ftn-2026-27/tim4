# Three stages: the first finds the project files, the second builds and publishes the
# server with the SDK, and only the published output moves to the much smaller ASP.NET
# runtime image. The SDK, sources and intermediate files never reach the final image.

# Keeps only the files that decide the restore: every .csproj, at its own path, and the
# central Directory.*.props. No project is listed by hand, so a new module needs no change here.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS projects
WORKDIR /src
COPY . .
RUN find . -type f ! -name '*.csproj' ! -name 'Directory.*.props' -delete


FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first, so the package restore layer is reused while only source code
# changes: Docker compares the copied files, and they stay the same until a project changes.
COPY --from=projects /src .
RUN dotnet restore Host.Api/Host.Api.csproj

COPY . .
RUN dotnet publish Host.Api/Host.Api.csproj --configuration Release --no-restore --output /app/publish /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# The image folder becomes a volume. It is created here and given to the unprivileged user,
# so the new volume inherits an owner the application can write to.
RUN mkdir images && chown "$APP_UID" images

COPY --from=build /app/publish .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Host.Api.dll"]
