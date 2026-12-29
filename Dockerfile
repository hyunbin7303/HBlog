FROM node:24-alpine AS admin
WORKDIR /admin
COPY ["admin/package.json", "admin/package-lock.json", "./"]
RUN npm ci --no-audit --no-fund
COPY admin/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["src/HBlog.Domain/*.csproj", "HBlog.Domain/"]
COPY ["src/HBlog.Application/*.csproj", "HBlog.Application/"]
COPY ["src/HBlog.Contract/*.csproj", "HBlog.Contract/"]
COPY ["src/HBlog.Infrastructure/*.csproj", "HBlog.Infrastructure/"]
COPY ["src/HBlog.Infrastructure/Data/UserSeedData.json", "HBlog.Infrastructure/Data/"]
COPY ["src/HBlog.Api/HBlog.Api.csproj", "HBlog.Api/"]
RUN dotnet restore "./HBlog.Api/HBlog.Api.csproj"
COPY . .

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./src/HBlog.Api/HBlog.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
# Give the large buffers used for photos straight back to the system. Without this,
# memory grows with every upload until a 512 MB server is killed.
ENV MALLOC_ARENA_MAX=2 MALLOC_MMAP_THRESHOLD_=131072 MALLOC_TRIM_THRESHOLD_=131072
COPY --from=publish /app/publish .
COPY --from=admin /admin/dist ./wwwroot/admin
CMD exec dotnet HBlog.Api.dll --urls "http://+:${PORT:-8080}"