# Meeting Room Booking

A clean, lightweight full-stack Meeting Room Booking web application built with **ASP.NET Core 8** (Web API + EF Core + SQLite) and **Angular 20** (Standalone Components + Reactive Forms + plain CSS).

Employees can browse pre-seeded meeting rooms, view daily room schedules, create bookings with strict conflict and working-hour rules, cancel bookings after confirmation, and search for free rooms by time slot and minimum seating capacity.

## Features

- **Pre-seeded Rooms**: Automatically creates `meetingrooms.db` via EF Core `EnsureCreated()` and idempotently seeds 5 varied meeting rooms (capacities 4–24, floors 1–4) on first startup.
- **Daily Room Schedule**: View a room's bookings for any date (defaulting to today) ordered chronologically by start time.
- **Conflict-Free Booking**: Validates required fields, working hours (`08:00`–`20:00` inclusive, same calendar day), max 4-hour duration, no past bookings, and no same-room overlaps while allowing back-to-back bookings.
- **Safe Cancellation**: Cancels bookings only after an explicit user confirmation dialog.
- **Find Free Rooms (Extra 1)**: Search available rooms by date, start time, end time, and minimum seating capacity, then click any room to jump straight into booking with the time slot pre-filled.
- **Deterministic xUnit Test Suite (Extra 2)**: 58 unit tests using in-memory SQLite and a deterministic `TimeProvider` covering all booking rules, overlap geometries, boundary conditions, cancellation, and availability search.
- **Docker Compose Setup (Extra 3)**: Multi-stage Dockerfiles for backend and frontend (Nginx serving Angular and reverse-proxying `/api` to the backend) with a persistent Docker volume for SQLite.

## Tech Stack & Architecture

- **Backend (`backend/MeetingRoomBooking.Api`)**: ASP.NET Core 8 (`net8.0`), EF Core SQLite, Mapster (`IMapper` + centralized `MappingConfig`), lightweight `Result` / `Result<T>` (`ErrorType`: `None`, `Validation`, `Conflict`, `NotFound`), injected .NET `TimeProvider`, Swashbuckle/Swagger, CORS.
- **Tests (`backend/MeetingRoomBooking.Tests`)**: xUnit + in-memory SQLite + `FixedTimeProvider`.
- **Frontend (`frontend/`)**: Angular 20 Standalone Components, Reactive Forms, dedicated HTTP services (`RoomService`, `BookingService`), native HTML5 date/time inputs, plain CSS (no UI component frameworks).
- **Containerization**: `backend/Dockerfile`, `frontend/Dockerfile` (`node:22-alpine` + `nginx:alpine`), `frontend/nginx.conf`, and root `docker-compose.yml`.

## Quick Start with Docker

Prerequisites: Docker and Docker Compose.

```bash
docker compose up --build
```

- **Frontend (Angular via Nginx)**: http://localhost:4200
- **Backend Swagger UI**: http://localhost:5000/swagger

SQLite data is stored in the named Docker volume `sqlite_data` mounted at `/app/data/meetingrooms.db`, so bookings persist across container restarts. Stop with `docker compose down` (or `docker compose down -v` to reset the database).

## Manual Local Run

Prerequisites: [.NET 8+ SDK](https://dotnet.microsoft.com/) and [Node.js 20+ / npm](https://nodejs.org/).

### 1. Run the Backend API

```bash
cd backend/MeetingRoomBooking.Api
dotnet run
```

- Starts at http://localhost:5000 (Swagger at http://localhost:5000/swagger).
- Automatically initializes `meetingrooms.db` and seeds 5 rooms on startup.

### 2. Run the Frontend App

In a second terminal:

```bash
cd frontend
npm install
npm start
```

- Starts at http://localhost:4200 and communicates with `http://localhost:5000/api` (CORS enabled on the backend).

## Running Unit Tests

```bash
dotnet test backend/MeetingRoomBooking.sln
```

Runs all 58 xUnit tests covering booking validations, exact boundaries (`08:00`, `20:00`, 4 hours, current time), past-time rejection, multi-day rejection, overlap geometries vs. back-to-back bookings, cancellation, idempotent room seeding, and available-rooms search.

## API Endpoints

All validation, not-found, and conflict failures return a uniform JSON payload: `{ "message": "..." }`.

| Method | Endpoint | Description | Status Codes |
|--------|----------|-------------|--------------|
| `GET` | `/api/rooms` | List all 5 seeded meeting rooms | `200` |
| `GET` | `/api/rooms/{id}/bookings?date=YYYY-MM-DD` | List bookings for a room on a date, ordered by `startTime` ascending | `200`, `400`, `404` |
| `POST` | `/api/bookings` | Create a booking after validating all scheduling rules and overlaps | `201`, `400`, `404`, `409` |
| `DELETE` | `/api/bookings/{id}` | Cancel an existing booking | `204`, `404` |
| `GET` | `/api/rooms/available?startTime={ISO}&endTime={ISO}&minCapacity={int}` | Find free rooms with `capacity >= minCapacity` (default `1`) and no overlap | `200`, `400` |

## Booking Rules

- `Title` and `BookedBy` are required (whitespace-only rejected; values trimmed).
- Target `RoomId` must exist (`404` if not found).
- `EndTime` must be strictly after `StartTime`.
- Bookings cannot start in the past.
- Bookings must be on the same calendar day within `08:00`–`20:00` inclusive.
- Maximum duration is `4` hours inclusive.
- Overlap conflict (`409`) occurs when `existing.StartTime < requested.EndTime && existing.EndTime > requested.StartTime`; back-to-back bookings (e.g., `09:00–10:00` and `10:00–11:00`) are allowed.

## Assumptions & Future Improvements

### Assumptions
- Single office timezone: working hours (`08:00`–`20:00`) and past-time checks evaluate consistently in the server's local timezone (UTC by default inside Docker; can be customized via the `TZ` environment variable if needed).
- Open employee usage without authentication/authorization or room CRUD, matching project scope.
- Any existing booking can be cancelled after explicit user confirmation.

### Future Improvements
- Add recurring bookings and room equipment/amenity filters (e.g., projector, whiteboard).
- Add employee authentication (SSO/OIDC) so only the organizer or an admin can cancel a booking.
- Add calendar/timeline grid visualization and optional email/ICS calendar invite export.
- Add database-level optimistic concurrency or serialized transaction locking for high-concurrency multi-instance deployments (e.g., PostgreSQL).
