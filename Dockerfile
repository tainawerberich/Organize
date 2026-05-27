FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# copy csproj and restore as distinct layers
COPY *.sln .
COPY Organize.csproj ./
RUN dotnet restore "Organize.csproj"

# copy everything else and publish
COPY . .
RUN dotnet publish "Organize.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# let the platform provide PORT env var; bind Kestrel to all interfaces
ENV ASPNETCORE_URLS="http://0.0.0.0:$PORT"

ENTRYPOINT ["dotnet", "Organize.dll"]
