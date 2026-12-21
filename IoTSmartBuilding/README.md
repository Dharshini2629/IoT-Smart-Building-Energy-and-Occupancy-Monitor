# IoT Smart Building Energy and Occupancy Monitor

A layered, database-backed C# (.NET) console application for monitoring IoT building zones, sensor readings, threshold alerts, maintenance work orders, and energy tariff costs using Microsoft SQL Server.

## Assumptions and AI assistance

- Tariff assumption: the first 100 kWh cost Rs. 5 per kWh, and additional consumption costs Rs. 8 per kWh; these are project assumptions, not supplied rates.
- Temperature readings are accepted from -50 to 100 Celsius, and power readings from 0 to 100,000 kWh.
- An available technician is active and has no work order in the `Assigned` state. Closing that order releases them for another assignment.
- Readings use SQL Server local server time (`SYSDATETIME`) for the 30-minute offline and five-minute duplicate-alert windows.
- AI assistance was used to review the implementation and make the entry-point and workflow updates; the project owner should review and understand the submitted code.

## Project Structure & Architecture

The project follows a clean N-tier architecture matching professional enterprise patterns:

```text
IoTSmartBuilding/
├── Dao/               # Data Access Object layer (`SqlSmartBuildingDao.cs`) handling direct SQL queries
├── Database/          # Numbered SQL setup, sample data, view, report and transaction scripts
├── Entities/          # Domain entity classes (`Building`, `Zone`, `Device`, `Reading`, `ThresholdRule`, `Alert`, `WorkOrder`, `Technician`, etc.)
├── Exceptions/        # Custom exception hierarchy (`SmartBuildingException`, `ValidationException`, and rule exceptions)
├── Main/              # Interactive menu console application (`MainModule.cs`)
├── Services/          # Service contract (`ISmartBuildingService.cs`) and business logic implementation (`SmartBuildingServiceImpl.cs`)
├── Strategies/        # Extensible calculation and processing strategies
├── Util/              # Configuration reader (`PropertyReader`) and SQL connection factory (`DbConnection`)
├── Tests/             # NUnit test project (`SmartBuildingTests.cs`) covering unit & integration tests
├── appsettings.json   # SQL Server connection settings
└── Program.cs         # Application entry point; delegates the menu to `MainModule.Run`
```

---

## Database Setup (SQL Server / SSMS)

1. Open SQL Server Management Studio (SSMS) and run the ordered scripts in `Database/`:
   - `01_CreateDatabase.sql`
   - `02_CreateTables.sql` — Creates all nine tables, constraints and foreign keys.
   - `03_InsertSampleData.sql` — Adds master and transaction sample rows.
   - `04_CreateViews.sql` — Creates `vw_EnergyPerZone`.
   - `05_Reports.sql` — Contains R1, R2 and grouped R3 queries.
   - `06_Transactions.sql` — Demonstrates a multi-table commit and a rollback.
   - `ER-Diagram.md` — Entity-relationship diagram.
   - The previous combined scripts under `../SQl/` are retained as legacy copies; use the ordered scripts above for a clean setup.
2. Configure `appsettings.json` with your SQL Server hostname and authentication settings (`IntegratedSecurity: true` for Windows Authentication, or username/password).

---

## Functional Requirements (FR1 – FR5) & Business Rules (BR1 – BR4)

### 1. FR1: Register Buildings, Zones, and Devices
- Register buildings with name, address, and city.
- Register zones linked to buildings with floor numbers.
- Register devices (`Power` or `Temperature`) linked to zones with serial numbers and installation dates.

### 2. FR2: Sensor Readings & Sample Generation
- **Add Sensor Reading (`BR1`):** Validates device existence and enforces physical limits; a recent reading restores the device to Online. Limits:
  - Temperature (`Celsius`): `-50` to `100`.
  - Power (`kWh`): `0` to `100,000`.
- **Generate Sample Readings:** Automatically generates randomized sample readings for stress testing and monitoring simulation.

### 3. FR3: Threshold Rules & Alerts
- Define threshold rules with metric type, min/max bounds, and units (`Celsius` or `kWh`).
- Assign rules to devices (`DeviceThresholdRule`).
- **Duplicate Alert Suppression (`BR3`):** Automatically detects rule breaches upon adding readings. If an alert for the same device and rule occurred within the last 5 minutes, duplicate alerts are suppressed.
- View all triggered alerts with severity and status.

### 4. FR4: Work Order Management (`BR4`)
- Create maintenance work orders for devices.
- Assign work orders to active technicians (validates technician availability and that work orders are `Open`).
- Close work orders (updates status to `Closed` and records timestamp).

### 5. FR5: Energy Consumption & Tariff Calculation
- Calculate and display total energy consumption (`kWh`) for a zone over a date range.
- Applies a **Two-Slab Tariff Calculation**:
  - First `100 kWh`: ₹5 per kWh.
  - Consumption above `100 kWh`: ₹8 per kWh.

---

## Reports (R1 – R3) & Automated Tasks

- **R1: Energy Per Zone Per Day:** Aggregates persisted Power-device `kWh` rows from `Reading`, joined to Device, Zone and Building, grouped by the selected date and zone. The report reads the stored measurements directly, so it does not depend on a separately deployed `vw_EnergyPerZone` view.
- **R2: Offline Devices Report (`BR2`):** Marks devices without a reading in the last 30 minutes as `Offline` and lists offline devices.
- **R3: Work Orders By Status:** Displays work-order totals grouped by status (`Open`, `Assigned`, `Closed`).
- **Timer Simulator:** Background `System.Timers.Timer` to periodically simulate live sensor readings.

---

## How to Run the Application

From the `IoTSmartBuilding` directory:

```bash
dotnet build
dotnet run
```

`MainModule` launches an interactive console menu with 17 options covering all features, reports, and simulators.

---

## How to Run Unit Tests

From the `IoTSmartBuilding` directory:

```powershell
$env:IOTSMARTBUILDING_DATABASE = "IoTSmartBuildingDB_Test"
dotnet test .\Tests\IoTSmartBuilding.Tests.csproj --collect:"XPlat Code Coverage" --results-directory Tests\TestResults\CoverageImprovement79c
Remove-Item Env:IOTSMARTBUILDING_DATABASE
```

The NUnit suite contains unit, SQL-backed integration, console-menu and coverage improvement tests covering business rules, tariff slabs, exception handling, grouped reports, database operations and menu routing. Verified on 21 December 2026: **67 passed, 0 failed, 0 skipped**. Line coverage is **88.05% (1,401/1,591)** and branch coverage is **88.63% (351/396)**. The HTML report and text summary are in `Tests/CoverageReport/`, and the raw Cobertura XML is in `Tests/TestResults/CoverageImprovement79c/`. Integration tests require a disposable SQL Server test database.
