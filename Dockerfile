FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["IdeaForge/IdeaForge.csproj", "IdeaForge/"]
RUN dotnet restore "IdeaForge/IdeaForge.csproj"

COPY . .
WORKDIR /src/IdeaForge
RUN dotnet publish "IdeaForge.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "IdeaForge.dll"]
