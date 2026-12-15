FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["dotnet-movie-api.csproj", "./"]
RUN dotnet restore "dotnet-movie-api.csproj"

COPY . .
RUN dotnet publish "dotnet-movie-api.csproj" --configuration Release --output /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "dotnet-movie-api.dll"]
