# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Cinema.Gateway.Admin/Cinema.Gateway.Admin&Client.csproj", "Cinema.Gateway.Admin/"]
COPY ["Cinema.DTOs/Model.csproj", "Cinema.DTOs/"]

RUN dotnet restore "Cinema.Gateway.Admin/Cinema.Gateway.Admin&Client.csproj"

COPY ["Cinema.Gateway.Admin/", "Cinema.Gateway.Admin/"]
COPY ["Cinema.DTOs/", "Cinema.DTOs/"]

WORKDIR "/src/Cinema.Gateway.Admin"
RUN dotnet publish "Cinema.Gateway.Admin&Client.csproj" -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
COPY ["Cinema.Gateway.Admin/ocelot.Docker.json", "./ocelot.json"]
ENTRYPOINT ["dotnet", "Cinema.Gateway.Admin&Client.dll"]
