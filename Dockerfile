# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files first for layer caching
COPY EwnTodoApi.sln ./
COPY EwnTodoApi/EwnTodoApi.csproj EwnTodoApi/
COPY EwnTodoApi.Tests/EwnTodoApi.Tests.csproj EwnTodoApi.Tests/
RUN dotnet restore

# Copy everything else and build
COPY . .
RUN dotnet publish EwnTodoApi/EwnTodoApi.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "EwnTodoApi.dll"]
