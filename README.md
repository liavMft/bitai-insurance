# BitAi Insurance — V1

ASP.NET Core (.NET 8) web application for car insurance quote requests.  
Hebrew RTL UI · Bootstrap 5 · jQuery · PostgreSQL · Serilog

---

## Quick Start (Visual Studio 2022 + PostgreSQL)

### Prerequisites
- Visual Studio 2022 (17.8+) with the **ASP.NET and web development** workload
- .NET 8 SDK
- PostgreSQL 14+ running locally on `localhost:5432`

---

### 1. Clone the repository

```
git clone https://github.com/liavMft/bitai-insurance.git
cd bitai-insurance
```

---

### 2. Create the PostgreSQL database

Open **pgAdmin** (or `psql`) and run:

```sql
CREATE DATABASE bitai_insurance;
```

Then connect to `bitai_insurance` and run `database/schema.sql` to create the schema and table:

```
psql -U postgres -d bitai_insurance -f database/schema.sql
```

---

### 3. Configure the connection string

Open `BitAi.Insurance.Web/appsettings.json` and replace the `DefaultConnection` value:

```json
"DefaultConnection": "Host=localhost;Port=5432;Database=bitai_insurance;Username=postgres;******"
```

For a default PostgreSQL installation the password is `postgres`.

> **Tip (VS2022):** To avoid storing credentials in source code, use *User Secrets*:
> right-click the project → **Manage User Secrets** and add:
> ```json
> { "ConnectionStrings": { "DefaultConnection": "Host=localhost;Port=5432;Database=bitai_insurance;Username=postgres;******" } }
> ```

---

### 4. Run the application

Open `BitAi.Insurance.Web/BitAi.Insurance.Web.csproj` in Visual Studio 2022, set it as the startup project, and press **F5** (or `Ctrl+F5`).

Or from the CLI:

```
cd BitAi.Insurance.Web
dotnet run
```

The app will be available at `https://localhost:xxxx` (port shown in the console).

---

## Application Overview

### UI — Multi-step form

| Step | Section |
|------|---------|
| 1    | פרטי הרכב — plate number + auto-fill from Israeli transport API |
| 2    | פרטי הנהג — driver details |
| 3    | פרטי הביטוח המבוקש — coverage type & add-ons |

### API Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| GET    | `/api/vehicle/{plate}` | Proxy to Israeli transport data API — returns vehicle details |
| POST   | `/api/insurancerequest` | Saves the full 3-step form payload to PostgreSQL |

### Logging

- **Serilog** writes structured logs to the console and to `logs/app-YYYYMMDD.log`
- A **Correlation ID** (`X-Correlation-ID`) is generated per request, returned in response headers, and included in every log entry
- Global exception handler catches unhandled exceptions and returns a safe JSON error response

---

## Quick Test Flow

1. Navigate to the app root — you should see the Hebrew 3-step form.
2. **Step 1:** Enter an Israeli plate number (e.g. `1234567`) and click **משוך פרטים** — vehicle details should be auto-populated.
3. **Step 2:** Fill in driver details.
4. **Step 3:** Select coverage type and click **שלח בקשה**.
5. On success the form resets and displays the new request ID.
6. Verify the record in PostgreSQL: `SELECT * FROM "BitAi".car_insurance_requests;`

---

## Project Structure

```
BitAi.Insurance.Web/
├── Controllers/
│   ├── InsuranceRequestController.cs
│   └── VehicleController.cs
├── Data/
│   └── PostgresDb.cs
├── Middleware/
│   └── CorrelationIdMiddleware.cs
├── Models/
│   └── InsuranceRequestDto.cs
├── wwwroot/
│   ├── index.html
│   └── assets/
│       ├── css/style.css
│       └── js/app.js
├── appsettings.json
└── Program.cs
database/
└── schema.sql
```
