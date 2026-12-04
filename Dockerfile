# Build: docker build -t fridge-chef .
# Run:   docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="Host=...;Password=...;SSL Mode=Require" -e Gemini__ApiKey=... fridge-chef
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Fridge Chef/Fridge Chef.csproj", "Fridge Chef/"]
RUN dotnet restore "Fridge Chef/Fridge Chef.csproj" -r linux-x64 -p:PublishReadyToRun=true
COPY ["Fridge Chef/", "Fridge Chef/"]
# ReadyToRun: compiled ahead of time, so a cold start on a sleeping free instance is quicker.
RUN dotnet publish "Fridge Chef/Fridge Chef.csproj" -c Release -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The host's proxy terminates HTTPS and forwards the real scheme and client IP.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Proxy__Trusted=true
EXPOSE 8080
USER $APP_UID
# Point the host's health check at /health.
ENTRYPOINT ["dotnet", "Fridge Chef.dll"]
