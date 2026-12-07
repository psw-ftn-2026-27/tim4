# Two stages: the SDK image builds and publishes the server, and only the published output
# moves to the much smaller ASP.NET runtime image. The SDK, sources and intermediate files
# never reach the final image.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first, so the package restore layer is reused while only source code changes.
COPY Directory.Build.props Directory.Packages.props ./
COPY Host.Api/Host.Api.csproj Host.Api/
COPY Shared/Shared.Api/Shared.Api.csproj Shared/Shared.Api/
COPY Shared/Shared.Application/Shared.Application.csproj Shared/Shared.Application/
COPY Shared/Shared.Domain/Shared.Domain.csproj Shared/Shared.Domain/
COPY Shared/Shared.Infrastructure/Shared.Infrastructure.csproj Shared/Shared.Infrastructure/
COPY Modules/Identity/Identity/Identity.csproj Modules/Identity/Identity/
COPY Modules/Identity/Identity.Contracts/Identity.Contracts.csproj Modules/Identity/Identity.Contracts/
COPY Modules/Exploration/Exploration.Api/Exploration.Api.csproj Modules/Exploration/Exploration.Api/
COPY Modules/Exploration/Exploration.Application/Exploration.Application.csproj Modules/Exploration/Exploration.Application/
COPY Modules/Exploration/Exploration.Contracts/Exploration.Contracts.csproj Modules/Exploration/Exploration.Contracts/
COPY Modules/Exploration/Exploration.Domain/Exploration.Domain.csproj Modules/Exploration/Exploration.Domain/
COPY Modules/Exploration/Exploration.Infrastructure/Exploration.Infrastructure.csproj Modules/Exploration/Exploration.Infrastructure/
COPY Modules/Games/Games.Api/Games.Api.csproj Modules/Games/Games.Api/
COPY Modules/Games/Games.Application/Games.Application.csproj Modules/Games/Games.Application/
COPY Modules/Games/Games.Contracts/Games.Contracts.csproj Modules/Games/Games.Contracts/
COPY Modules/Games/Games.Domain/Games.Domain.csproj Modules/Games/Games.Domain/
COPY Modules/Games/Games.Infrastructure/Games.Infrastructure.csproj Modules/Games/Games.Infrastructure/
COPY Modules/Social/Social.Api/Social.Api.csproj Modules/Social/Social.Api/
COPY Modules/Social/Social.Application/Social.Application.csproj Modules/Social/Social.Application/
COPY Modules/Social/Social.Contracts/Social.Contracts.csproj Modules/Social/Social.Contracts/
COPY Modules/Social/Social.Domain/Social.Domain.csproj Modules/Social/Social.Domain/
COPY Modules/Social/Social.Infrastructure/Social.Infrastructure.csproj Modules/Social/Social.Infrastructure/
COPY Modules/Payment/Payment.Api/Payment.Api.csproj Modules/Payment/Payment.Api/
COPY Modules/Payment/Payment.Application/Payment.Application.csproj Modules/Payment/Payment.Application/
COPY Modules/Payment/Payment.Contracts/Payment.Contracts.csproj Modules/Payment/Payment.Contracts/
COPY Modules/Payment/Payment.Domain/Payment.Domain.csproj Modules/Payment/Payment.Domain/
COPY Modules/Payment/Payment.Infrastructure/Payment.Infrastructure.csproj Modules/Payment/Payment.Infrastructure/
COPY Modules/Positions/Positions.Api/Positions.Api.csproj Modules/Positions/Positions.Api/
COPY Modules/Positions/Positions.Application/Positions.Application.csproj Modules/Positions/Positions.Application/
COPY Modules/Positions/Positions.Contracts/Positions.Contracts.csproj Modules/Positions/Positions.Contracts/
COPY Modules/Positions/Positions.Domain/Positions.Domain.csproj Modules/Positions/Positions.Domain/
COPY Modules/Positions/Positions.Infrastructure/Positions.Infrastructure.csproj Modules/Positions/Positions.Infrastructure/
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
