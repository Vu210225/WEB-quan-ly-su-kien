# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj and restore
COPY ["Web_quan_ly_su_kien/Web_quan_ly_su_kien.csproj", "Web_quan_ly_su_kien/"]
RUN dotnet restore "Web_quan_ly_su_kien/Web_quan_ly_su_kien.csproj"

# Copy remaining source and publish
COPY . .
WORKDIR "/src/Web_quan_ly_su_kien"
RUN dotnet publish "Web_quan_ly_su_kien.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

RUN mkdir -p /app/data /app/wwwroot/uploads/events

ENV ASPNETCORE_URLS=http://+:8080
ENV DatabaseProvider=Sqlite
ENV ConnectionStrings__SqliteConnection="Data Source=/app/data/quanlysukien.db"
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Web_quan_ly_su_kien.dll"]
