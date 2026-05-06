FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["Messeges.Moderation/Messeges.Moderation.csproj", "Messeges.Moderation/"]
RUN dotnet restore "Messeges.Moderation/Messeges.Moderation.csproj"

COPY . .
WORKDIR "/src/Messeges.Moderation"
RUN dotnet publish "Messeges.Moderation.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "Messeges.Moderation.dll"]
