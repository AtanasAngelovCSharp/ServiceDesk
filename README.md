# ServiceDesk

ServiceDesk is an ASP.NET Core MVC web application for managing repair requests in a service center for office equipment — printers, multifunction devices (MFC), laptops and desktop computers.

Customers register, add their devices and open repair requests. The staff assigns each request to a technician, sets the status and the price and tracks it until it is completed or cancelled. Both sides can leave notes under a request.

## Roles

| Role | What it can do |
|---|---|
| **Guest** | Home page, register, log in |
| **User** (customer) | Sees **only their own** devices and requests. Adds and edits their devices, opens new requests for them and writes notes. Cannot change status, price or technician. |
| **Administrator** (staff) | Full access: all customers, devices, technicians and requests, editing and deleting, and the **Admin area** with a dashboard and the list of registered users |

Every new registration gets the **User** role and a linked customer profile. The administrator account is created on the first start (see [Credentials](#credentials)).

## Features

- **Accounts** — registration (full name, e-mail, phone, password) and login with ASP.NET Core Identity; Bulgarian pages and error messages; account lockout after repeated failed logins
- **Admin area** (`/Admin`) — dashboard with customers, devices, technicians, open and unassigned requests, and a table of all users with their role and whether they have a customer profile
- **Service requests**
  - List with **search** (title, device, customer), **filter by status** and **pagination**; the filter is kept in the address and between pages
  - Details page with device, customer, technician, dates and price
  - **Notes** — a conversation under every request between the customer and the staff
  - Create, edit and delete (edit and delete are for administrators only); the completion date is set automatically when a request becomes `Completed`
- **Devices** — CRUD; a device with requests cannot be deleted, so the request history is kept
- **Customers** — CRUD for the staff; a customer with devices cannot be deleted
- **Technicians** — CRUD with the number of active requests; deleting a technician keeps their requests as unassigned
- **Home dashboard** — number of new, in progress, waiting for parts and completed requests
- **Messages** — a success or error message after every action (TempData)
- **Error pages** — custom 404 and 500 pages
- **Validation** — server-side (Data Annotations + `ModelState`) and client-side (jQuery Validation), with messages in Bulgarian
- **Seed data** — sample customers, devices, technicians and requests, so the application is not empty on the first run

## Security

| Threat | Protection |
|---|---|
| **CSRF** | `[ValidateAntiForgeryToken]` on every POST action |
| **XSS** | Razor encodes all output; user text is never rendered with `Html.Raw` |
| **SQL injection** | Only EF Core LINQ queries, which are parameterized |
| **Access to other users' data (IDOR)** | Every action with an id checks that the record belongs to the logged-in customer; a foreign record returns 404, so it is not even revealed that it exists |
| **Parameter tampering** | The selected device / customer / technician must exist; for customers the owner, status, price and technician are always set on the server, whatever the form sends |
| **Over-posting** | Forms are bound to view models that contain only the editable fields, never to entities |
| **Open redirect** | The login `returnUrl` is accepted only if it is a local URL |
| **Brute force** | Account lockout after repeated failed logins |
| **Authorization** | `[Authorize]` on all data pages, `[Authorize(Roles = "Administrator")]` on staff pages and the Admin area; hiding a button is never the only protection |

## Technologies

- .NET 8, ASP.NET Core MVC, Razor Pages (Identity UI)
- ASP.NET Core Identity with roles
- Entity Framework Core 8 (code-first, migrations)
- Microsoft SQL Server (LocalDB)
- Razor views, partial views, Areas, Bootstrap 5
- jQuery Validation / jQuery Validation Unobtrusive
- xUnit, Moq, EF Core InMemory, coverlet

## Architecture

```
ServiceDesk/
├── Areas/
│   ├── Admin/           Admin area: dashboard controller and views
│   └── Identity/        Customized login and registration pages
├── Common/              Constants: validation limits, role names, TempData keys
├── Controllers/         Thin MVC controllers: access check → service → view or redirect
├── Data/
│   ├── Models/          Entities: ApplicationUser, Customer, Device, Technician, ServiceRequest, RequestNote (+ enums)
│   ├── Configurations/  IEntityTypeConfiguration classes: relations, delete behavior, seed data
│   ├── Migrations/      EF Core migrations
│   └── ApplicationDbContext.cs
├── Infrastructure/      Seeding of roles and the admin user, enum display names, Bulgarian Identity errors
├── Services/            Business logic and database queries
│   └── Interfaces/      Service contracts, registered in Program.cs (DI)
├── ViewModels/          Models passed to the views — entities are never sent to views directly
├── Views/               Razor views, _Layout, partials (_StatusBadge, _Notifications, _LoginPartial)
└── ServiceDesk.Tests/   Unit tests
```

### Database relations

- `ApplicationUser` 1 — 0..1 `Customer` (a customer added by the staff has no account)
- `Customer` 1 — N `Device`
- `Device` 1 — N `ServiceRequest`
- `Technician` 1 — N `ServiceRequest` (a request may have no technician yet)
- `ServiceRequest` 1 — N `RequestNote`
- `ApplicationUser` 1 — N `RequestNote` (the author of the note)

### Layers

The application has three layers. Each layer talks only to the one below it.

| Layer | Folder | Responsibility |
|---|---|---|
| **Presentation** | `Controllers/`, `Views/`, `Areas/`, `ViewModels/` | Receives the request, checks access, validates the input and chooses the view or redirect. No database code. |
| **Business logic** | `Services/` | Rules of the application and all database queries. Works only with view models in and out. |
| **Data** | `Data/` | Entities, `ApplicationDbContext`, entity configurations, migrations and seed data |

Controllers depend on the service **interfaces** (`IDeviceService`, …), not on the classes. The implementations are registered in `Program.cs` with the built-in dependency injection (`AddScoped`), so a controller can be tested with a Moq mock instead of a real database.

### Services

| Service | What it does |
|---|---|
| `CustomerService` | Customer CRUD, creates the customer profile on registration, finds the customer of the logged-in user (`GetIdByUserIdAsync`), blocks deletion of customers with devices |
| `DeviceService` | Device CRUD, list of all devices or only one customer's devices, ownership check (`IsOwnedByAsync`), customer drop-down, blocks deletion of devices with requests |
| `ServiceRequestService` | Request CRUD; search, status filter and pagination; ownership check; notes (`AddNoteAsync`); drop-downs for devices and technicians; home dashboard numbers; sets the completion date when a request becomes `Completed` |
| `TechnicianService` | Technician CRUD with the number of active requests; on deletion their requests become unassigned |
| `AdminService` | Admin dashboard: counts of customers, devices, technicians, open and unassigned requests, and the list of users with their role |

All read queries use `AsNoTracking()` and `Select(...)` into a view model, so only the needed columns are loaded and entities never reach the views.

## Design decisions

- **A foreign record returns 404, not 403.** A 403 would tell the user that the id exists. With 404 nobody can find out which requests or devices other customers have.
- **The server decides, not the form.** For a customer the owner, status, price and technician are always overwritten on the server (`SetOwnerAsync`, `ModelState.Remove`). Hidden fields or edited HTML cannot change them.
- **View models instead of entities.** Every form has its own view model with only the editable fields. This prevents over-posting and keeps the views independent of the database.
- **Deletion is blocked instead of cascaded.** A customer with devices and a device with requests cannot be deleted, so the repair history is never lost by accident. The delete page explains why. Only notes are deleted together with their request (cascade), because they have no meaning without it.
- **Technicians can leave.** Deleting a technician sets `TechnicianId` of their requests to `null` instead of deleting the requests.
- **One customer profile per account.** `ApplicationUser` 1 — 0..1 `Customer`, so the staff can also add customers who have no account (e.g. walk-in customers).
- **Edit and delete of requests are for the staff only.** A customer opens a request and writes notes; the status and price are the service center's decision.
- **Pagination with a GET form.** The search text, status and page number are in the URL, so a filtered page can be refreshed, bookmarked or shared, and the filter is kept when moving between pages. The page number is limited with `Math.Clamp`, so `?page=999` shows the last page instead of an empty one.
- **Constants instead of magic numbers.** All length limits are in `Common/ValidationConstants.cs` and are used by the entities (database), the view models (validation) and the error messages, so they never get out of sync.

## Validation

Every input is checked on three levels:

| Level | How |
|---|---|
| **Client** | jQuery Validation Unobtrusive reads the Data Annotations of the view model and shows the errors before the form is sent (`_ValidationScriptsPartial`) |
| **Server** | The same Data Annotations are checked again with `ModelState.IsValid` — the client check can be turned off, the server one cannot. The controllers also check that the selected customer, device and technician really exist (and for a customer — that the device is their own) |
| **Database** | `[Required]` and `[MaxLength]` on the entities become `NOT NULL` and `nvarchar(n)` columns; the price is `decimal(18,2)`; foreign keys and delete behavior are set in `Data/Configurations` |

Main rules (from `ValidationConstants`):

| Field | Rule |
|---|---|
| Customer / technician / user full name | 3–100 characters |
| Phone | 7–20 characters, valid phone format |
| E-mail | valid e-mail, up to 100 characters |
| Address | up to 200 characters |
| Device brand, model, serial number | up to 50 characters each |
| Request title | 2–100 characters |
| Problem description | 10–1000 characters |
| Estimated price | 0–10 000 |
| Note | 2–500 characters |
| Password | at least 6 characters |

All error messages are in Bulgarian, including the Identity errors (`BulgarianIdentityErrorDescriber`).

## Seeding

Seeding happens in two places:

1. **Sample data — in the migrations.** `HasData(...)` in the entity configurations (`Data/Configurations`) adds:
   - 3 customers
   - 6 devices (printers, MFCs, laptops and PCs)
   - 3 technicians
   - 6 service requests in different statuses: 2 New, 1 In progress, 1 Waiting for parts, 2 Completed

   They are inserted by `dotnet ef database update`, so the lists, filters and the dashboard have data on the first run.
2. **Roles and the administrator — on start-up.** `Infrastructure/Extensions/WebApplicationExtensions` creates the `User` and `Administrator` roles and the administrator account from the `AdminUser` section of `appsettings.json`. It runs on every start but creates only what is missing, so it is safe to run many times. Identity users are created through `UserManager`, because their passwords must be hashed.

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server LocalDB (installed with Visual Studio, or via the SQL Server Express installer)
- EF Core CLI tools:

```bash
dotnet tool install --global dotnet-ef --version 8.0.32
```

### Setup

1. Clone the repository:

```bash
git clone https://github.com/AtanasAngelovCSharp/ServiceDesk.git
cd ServiceDesk
```

2. Restore packages:

```bash
dotnet restore
```

3. Create the database and apply the migrations (this also inserts the seed data):

```bash
dotnet ef database update --project ServiceDesk.csproj
```

4. Run the application:

```bash
dotnet run --project ServiceDesk.csproj
```

5. Open `http://localhost:5091` in a browser.

The roles and the administrator account are created automatically on the first start.

### Connection string

The connection string is in `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=ServiceDesk;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

It uses **Windows authentication** (`Trusted_Connection=True`), so no database username or password is needed. If you use a full SQL Server instance instead of LocalDB, change the `Server=` part, for example `Server=.;` or `Server=.\SQLEXPRESS;`.

### Credentials

| Account | E-mail | Password |
|---|---|---|
| Administrator | `admin@servicedesk.bg` | `admin123` |

The administrator account is read from the `AdminUser` section of `appsettings.json`. These are **test credentials for local use only** — for a real deployment change them, or move them to User Secrets / environment variables.

To try the **User** role, register a new account from the **Регистрация** link. It gets its own customer profile, so you can add devices and open requests straight away.

## Tests

The `ServiceDesk.Tests` project contains **104 unit tests** (xUnit):

- **Services** — tested against an EF Core InMemory database; every test gets its own empty database
- **Controllers** — tested with Moq: access to other users' data, forced values for customers, validation errors, redirects and messages
- **Infrastructure** — enum display names and the Bulgarian Identity error messages

Run the tests:

```bash
dotnet test
```

Run them with code coverage:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

Line coverage is about **77%**. Generated code (EF Core migrations, compiled Razor views) and `Program.cs` are excluded from the measurement in `ServiceDesk.Tests/coverlet.runsettings`. The report is written to `ServiceDesk.Tests/TestResults/<id>/coverage.cobertura.xml`.
