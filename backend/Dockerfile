FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props TaskManagement.sln ./
COPY src/TaskManagement.Domain/*.csproj src/TaskManagement.Domain/
COPY src/TaskManagement.Application/*.csproj src/TaskManagement.Application/
COPY src/TaskManagement.Infrastructure/*.csproj src/TaskManagement.Infrastructure/
COPY src/TaskManagement.Api/*.csproj src/TaskManagement.Api/
RUN dotnet restore src/TaskManagement.Api/TaskManagement.Api.csproj
COPY src/ src/
RUN dotnet publish src/TaskManagement.Api/TaskManagement.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "TaskManagement.Api.dll"]
