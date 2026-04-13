FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["FilmScriptPipeline.sln", "."]
COPY ["src/FilmScriptPipeline.Domain/FilmScriptPipeline.Domain.csproj", "src/FilmScriptPipeline.Domain/"]
COPY ["src/FilmScriptPipeline.Application/FilmScriptPipeline.Application.csproj", "src/FilmScriptPipeline.Application/"]
COPY ["src/FilmScriptPipeline.Infrastructure/FilmScriptPipeline.Infrastructure.csproj", "src/FilmScriptPipeline.Infrastructure/"]
COPY ["src/FilmScriptPipeline.Cli/FilmScriptPipeline.Cli.csproj", "src/FilmScriptPipeline.Cli/"]
RUN dotnet restore src/FilmScriptPipeline.Cli/FilmScriptPipeline.Cli.csproj

COPY src/ src/
RUN dotnet publish src/FilmScriptPipeline.Cli/FilmScriptPipeline.Cli.csproj -c Release -o /app

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/runtime:10.0-preview AS runtime
WORKDIR /app
COPY --from=build /app .
COPY agents/ agents/

ENTRYPOINT ["dotnet", "FilmScriptPipeline.dll"]
