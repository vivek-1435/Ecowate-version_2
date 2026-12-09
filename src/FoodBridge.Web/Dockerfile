FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/FoodBridge.Web/FoodBridge.Web.csproj", "src/FoodBridge.Web/"]
RUN dotnet restore "src/FoodBridge.Web/FoodBridge.Web.csproj"

COPY . .
WORKDIR "/src/src/FoodBridge.Web"
RUN dotnet publish "FoodBridge.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FoodBridge.Web.dll"]
