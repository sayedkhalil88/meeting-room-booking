FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY MeetingRoomBooking.Api/MeetingRoomBooking.Api.csproj MeetingRoomBooking.Api/
RUN dotnet restore MeetingRoomBooking.Api/MeetingRoomBooking.Api.csproj

COPY MeetingRoomBooking.Api/ MeetingRoomBooking.Api/
RUN dotnet publish MeetingRoomBooking.Api/MeetingRoomBooking.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN mkdir -p /app/data
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/meetingrooms.db"

EXPOSE 8080

ENTRYPOINT ["dotnet", "MeetingRoomBooking.Api.dll"]
