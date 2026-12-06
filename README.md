# CustomBuilds

Angular 22 storefront and administration for PlayStation and Xbox controller builds, accessories, checkout, and order tracking.

## Start locally

Use the .NET 10 SDK and Node 24. Set `ConnectionStrings__Application` to a reachable SQL Server database with the store and Identity migrations applied. With `.env` configured from `.env.example`, start Redis and the API from the project root:

```bash
docker compose up -d redis
dotnet run --project API/CustomBuilds.Api --urls http://127.0.0.1:5090
```

In a separate terminal:

```bash
cd FrontEnd
npm ci
npm start
```

Open http://localhost:4200. The Angular dev proxy forwards `/api` to .NET. A new database also needs store data. To create an administrator on host startup, set `AdminSeed__Email` and `AdminSeed__Password` in the API environment. Set `Jwt__Key` to a persistent random secret of at least 32 bytes before starting the API.

## SQL Server with Docker Compose

Copy `.env.example` to `.env`, set new passwords and a random JWT key, and run `docker compose up --build`. Open http://localhost:4000. The API uses Redis at `redis:6379` inside Compose. When running the API on the host, Redis is available at `127.0.0.1:6379` by default. If you change `REDIS_PORT`, set `ConnectionStrings__Redis` to the new address for the host API. Nginx serves Angular and proxies API requests on the same origin.

Apply the SQL Server migrations manually for both `ApplicationDbContext` and `ApplicationSecurityDbContext` against the shared database configured by `ConnectionStrings__Application`. `NormalizeStoreReferences` removes the four `LegacyStore*` archive tables. If upgrading from a schema older than `NormalizeStore` with records still in that old format, back up the database and migrate the records from the archive tables before applying `NormalizeStoreReferences`.

Set `ADMIN_EMAIL` and `ADMIN_PASSWORD` in `.env` to create the administrator when the API starts. Apply the Identity migrations before starting the API with these values. Subsequent starts keep the existing administrator and password.

Identity user and role keys use GUIDs. The API reads Identity data from the shared database. Accounts stored in an older separate Identity database require a separate transfer before switching.

Seq runs at http://localhost:5341 by default. Sign in as `admin` with `SEQ_ADMIN_PASSWORD` from `.env`. On a fresh volume, Seq prompts for a password change at first login. Serilog sends HTTP request completion events and CQRS handler execution logs to Seq. The `seq_data` volume retains the events across container restarts.

The API reads the JWT issuer, audience, cookie names, and token lifetimes from the `Jwt` section of `API/CustomBuilds.Api/appsettings.json`. Supply the signing key separately through `Jwt__Key`.

The API configures Serilog in `API/CustomBuilds.Api/appsettings.json`. It writes to the console, to rolling `logs/custombuilds-*.log` files, and to Seq. Docker keeps the log files in the `backend_logs` volume. Set `Serilog__WriteTo__Seq__Args__serverUrl` to override the local Seq address.

## Design previews and live notifications

Set `Cloudinary__CloudName`, `Cloudinary__ApiKey`, and `Cloudinary__ApiSecret` in the root `.env`. Docker Compose passes these settings only to the API. For a host-run API, export the same variables in the server process environment.

The base PS5 and Xbox images and their default previews are bundled in `FrontEnd/public/assets`. Cloudinary serves catalog images for designs, accessories, and controller modifications. The `Images` table stores their public IDs and delivery URLs. Built-in storefront artwork served from Cloudinary has delivery URLs in the frontend manifest and is protected from the daily cleanup.

Apply the `UseImageReferences` migration to link the uploaded catalog images and remove the old image and `Code` columns. The migration stops if it finds an old image it cannot link. To refresh links for built-in controller layers after provisioning a catalog, run:

```bash
docker compose exec -T backend dotnet CustomBuilds.Api.dll --import-catalog-images
```

Admins attach accessory photos and option thumbnails to the multipart save request. The Application image service uploads the file through the Infrastructure Cloudinary service and adds the image record through the repository. The item and image record commit together. The frontend serves promotional video files.

Signed-in shoppers receive live order placement and fulfillment updates in the header bell through `/hubs/notifications`. Events are sent to the order owner after the transaction commits. The bell keeps notifications for the current browser session in memory.

## Project structure

- `API/CustomBuilds.Api` contains ASP.NET Core controllers, HTTP validation responses, and dependency registration.
- `Core/CustomBuilds.Domain` contains catalog, order, and controller inventory entities.
- `Core/CustomBuilds.Application` contains repository contracts, commands, queries, validators, and the custom mediator. Scrutor discovers handlers and applies structured handler logging.
- `Infrastructure/CustomBuilds.Persistence` contains EF Core repositories, migrations, and the unit of work. Checkout reads controller and option prices from the database and reserves stock in the same transaction as the order.
- `Infrastructure/CustomBuilds.Infrastructure` configures Redis for shared catalog reads and order reports. Each cacheable read looks up its group's committed version by primary key. A write advances the affected versions in the same database transaction and clears their Redis prefixes after commit. Account-specific reads and checkout use current store data.
- `Infrastructure/CustomBuilds.Security` stores accounts with ASP.NET Core Identity in the shared store database and issues JWT access tokens and rotates refresh tokens in HttpOnly cookies.
- `FrontEnd/src/app/core/services/api` contains typed HTTP calls. `core/services/data` owns server-backed state. `core/services/local` owns browser preferences. Feature pages retain the storefront and admin layouts and reuse the shared dialog and drawer.

The API uses the signed-in shopper's account ID to find their server-side cart items. Controller drafts live in the browser. The API stores cart items and their selected options as database relations. `POST /api/orders/checkout` accepts `address` and `express`, reads the items from the cart, and clears it in the same transaction that creates the order. Checkout uses a test payment step.

## Build

Run `dotnet build CustomBuilds.sln` and `npm run build` inside `FrontEnd`. Changes made in the administration panel are saved to the database.

## Tests

Run `dotnet test CustomBuilds.sln` for the backend tests and `npm test -- --watch=false` inside `FrontEnd` for the Angular tests. These cover pricing, stock reservation, transaction rollback, cart ownership, and the cart's response to account changes.

List endpoints for orders, customers, parts, accessories, and designs support `taken` (the number of items already loaded) and `sectionSize` (the requested batch size). A positive section size returns `data` and `totalCount` (all records matching the filters). Omitting `sectionSize` or setting it to zero returns an array for callers that need the complete filtered list, such as CSV export.
