FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY HysBackend/HysBackend.csproj HysBackend/
RUN dotnet restore HysBackend/HysBackend.csproj

COPY HysBackend/. HysBackend/
RUN dotnet publish HysBackend/HysBackend.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "HysBackend.dll"]
