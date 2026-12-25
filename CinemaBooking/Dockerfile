# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["CinemaBooking/APICinema.csproj", "CinemaBooking/"]
COPY ["Cinema.BLL/Cinema.BLL.csproj", "Cinema.BLL/"]
COPY ["Cinema.DAL/Cinema.DAL.csproj", "Cinema.DAL/"]
COPY ["Cinema.DTOs/Model.csproj", "Cinema.DTOs/"]

RUN dotnet restore "CinemaBooking/APICinema.csproj"

COPY ["CinemaBooking/", "CinemaBooking/"]
COPY ["Cinema.BLL/", "Cinema.BLL/"]
COPY ["Cinema.DAL/", "Cinema.DAL/"]
COPY ["Cinema.DTOs/", "Cinema.DTOs/"]

WORKDIR "/src/CinemaBooking"
RUN dotnet publish "APICinema.csproj" -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "APICinema.dll"]
