FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY CMMC.API/*.csproj CMMC.API/
COPY CMMC.Application/*.csproj CMMC.Application/
COPY CMMC.Domain/*.csproj CMMC.Domain/
COPY CMMC.Infrastructure/*.csproj CMMC.Infrastructure/
RUN dotnet restore CMMC.API/CMMC.API.csproj
COPY . .
RUN dotnet publish CMMC.API/CMMC.API.csproj -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /out .
ENV PORT=8080 ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=30s --timeout=4s --retries=3 CMD dotnet CMMC.API.dll --check-live
ENTRYPOINT ["dotnet", "CMMC.API.dll"]
