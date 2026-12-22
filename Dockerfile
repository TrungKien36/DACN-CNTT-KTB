FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY NuGet.Config ./
COPY EnglishFun.Web/EnglishFun.Web.csproj EnglishFun.Web/
RUN dotnet restore EnglishFun.Web/EnglishFun.Web.csproj

COPY EnglishFun.Web/ EnglishFun.Web/
RUN dotnet publish EnglishFun.Web/EnglishFun.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/keys

EXPOSE 10000
ENTRYPOINT ["sh", "-c", "exec dotnet EnglishFun.Web.dll --urls http://0.0.0.0:${PORT:-10000}"]
