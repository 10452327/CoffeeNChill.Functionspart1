# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["CoffeeNChill.Gateway.csproj", "./"]
RUN dotnet restore "CoffeeNChill.Gateway.csproj"

COPY . .
RUN dotnet publish "CoffeeNChill.Gateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CoffeeNChill.Gateway.dll"]
