ARG APP_VERSION=local

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# restore dependencies
COPY Directory.Build.props .
COPY Cut.Data/Cut.Data.csproj Cut.Data/
COPY Cut.Web/Cut.Web.csproj Cut.Web/
RUN dotnet restore Cut.Web/Cut.Web.csproj

# build app
COPY Cut.Data/ Cut.Data/
COPY Cut.Web/ Cut.Web/
RUN dotnet publish Cut.Web/Cut.Web.csproj -c Release -o /app --no-restore

# final stage/image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ARG APP_VERSION
LABEL org.opencontainers.image.title="cut-app" \
      org.opencontainers.image.version="${APP_VERSION}"
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_URLS=http://+:80
ENV APP_VERSION="${APP_VERSION}"
EXPOSE 80

ENTRYPOINT ["dotnet", "Cut.Web.dll"]
