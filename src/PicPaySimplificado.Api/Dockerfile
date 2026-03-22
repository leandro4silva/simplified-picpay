FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore "src/PicPaySimplificado.Api/PicPaySimplificado.Api.csproj"
RUN dotnet publish "src/PicPaySimplificado.Api/PicPaySimplificado.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
RUN useradd --uid 10001 --create-home appuser
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
USER 10001

ENTRYPOINT ["dotnet", "PicPaySimplificado.Api.dll"]
