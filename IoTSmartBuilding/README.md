# IoT Smart Building Energy and Occupancy Monitor

A layered, database-backed C# (.NET) console application for monitoring IoT building zones, sensor readings, threshold alerts, maintenance work orders, and energy tariff costs using Microsoft SQL Server.

## Assumptions and AI assistance

- Tariff assumption: the first 100 kWh cost Rs. 5 per kWh, and additional consumption costs Rs. 8 per kWh; these are project assumptions, not supplied rates.
- Temperature readings are accepted from -50 to 100 Celsius, and power readings from 0 to 100,000 kWh.
- The supplied case study does not define an occupancy table, operation, or valid occupancy range for the C# track; occupancy is therefore not persisted or range-validated, and no extra rule was invented.
- An available technician is active and has no work order in the `Assigned` state. Closing that order releases them for another assignment.
- Readings use SQL Server local server time (`SYSDATETIME`) for the 30-minute offline and five-minute duplicate-alert windows.
- AI assistance was used to review the implementation and make the entry-point and workflow updates; the project owner should review and understand the submitted code.

## Project Structure & Architecture

The project follows a clean N-tier architecture matching professional enterprise patterns:

```text
IoTSmartBuilding/                         # Solution and application-project root
├── Program.cs                            # Entry point; forwards execution to MainModule.Run
├── IoTSmartBuilding.csproj                # Console app project (.NET 10; Microsoft.Data.SqlClient)
├── IoTSmartBuilding.slnx                  # Visual Studio solution
├── appsettings.json                       # SQL Server connection settings (configure locally)
├── Dao/
│   ├── ISmartBuildingDao.cs               # Database-operation contract
│   ├── SqlSmartBuildingDao.cs              # Parameterized T-SQL and SQL connection lifecycle
│   ├── ISmartBuildingService.cs           # Case-study service contract
│   └── SmartBuildingServiceImpl.cs         # Business rules and orchestration
├── Entities/                              # Data models and report DTOs
│   ├── Building.cs                        # Building
│   ├── Zone.cs                            # Building zone
│   ├── Device.cs                          # Power or temperature device
│   ├── Reading.cs                         # Sensor reading
│   ├── ThresholdRule.cs                   # Alert thresholds
│   ├── DeviceThresholdRule.cs              # Device/rule many-to-many junction
│   ├── Alert.cs                           # Threshold alert
│   ├── WorkOrder.cs                       # Maintenance work order
│   ├── Technician.cs                      # Technician record
│   ├── EnergyPerZone.cs                    # R1 result DTO
│   ├── EnergyConsumption.cs                # Energy result model
│   ├── WorkOrderStatusReport.cs             # Grouped R3 result DTO
│   ├── Sensor.cs                           # Sensor model
│   └── Occupancy.cs                        # Occupancy model
├── Exceptions/                            # SmartBuildingException and specific business exceptions
│   ├── SmartBuildingException.cs
│   ├── ValidationException.cs
│   ├── InvalidReadingException.cs
│   ├── DeviceOfflineException.cs
│   ├── DuplicateAlertException.cs
│   ├── TechnicianUnavailableException.cs
│   └── RecordNotFoundException.cs
├── Util/
│   ├── PropertyReader.cs                   # Reads appsettings.json and builds connection string
│   └── DbConnection.cs                     # Creates SqlConnection objects
├── Main/
│   ├── MainModule.cs                       # Menu loop, record selection and handlers
│   └── ReadingSimulator.cs                  # Cancellable background SQL reading loop
├── Strategies/                            # Present as an empty placeholder; current tariff uses CalculateTariff
├── Database/                              # Run numbered scripts in order (see Database/README.md)
│   ├── 01_CreateDatabase.sql
│   ├── 02_CreateTables.sql
│   ├── 03_InsertSampleData.sql
│   ├── 04_CreateViews.sql
│   ├── 05_Reports.sql
│   ├── 06_Transactions.sql
│   ├── ER-Diagram.md
│   └── README.md
├── Tests/
│   ├── IoTSmartBuilding.Tests.csproj       # NUnit, NUnit3TestAdapter and Coverlet
│   ├── SmartBuildingTests.cs               # Unit and SQL-backed integration tests
│   ├── MainModuleCoverageTests.cs          # Scripted console-menu test with a service proxy
│   └── TestResults/                        # Generated test and Cobertura coverage output
└── README.md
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
   - The existing combined script is at repository-root `SQl/Iot System.sql`; it was executed against an isolated test database, and its energy-view batch delimiter was corrected. It creates `IoTSmartBuildingDB` when run, so check the target database before executing it. Use the ordered scripts above for a clean setup.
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
- **Generate Sample Readings:** Generates and persists type-correct readings. Power devices generate `kWh`; Temperature devices generate `Celsius`. Each insert goes through the same validation, threshold and alert workflow as a manual reading.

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
- Calculate and display total energy consumption (`kWh`) for a zone over a date range. Only readings from `Power` devices with unit `kWh` are included; Temperature readings cannot contribute to energy totals.
- If no Power-device readings exist for the selected zone and dates, the console explains that no data is available rather than reporting a misleading zero-cost result.
- Applies a **Two-Slab Tariff Calculation**:
  - First `100 kWh`: ₹5 per kWh.
  - Consumption above `100 kWh`: ₹8 per kWh.

---

## Reports (R1 – R3) & Automated Tasks

- **R1: Energy Per Zone Per Day (`vw_EnergyPerZone` view):** Daily energy usage aggregated by building and zone.
- **R2: Offline Devices Report (`BR2`):** Refreshes status using the 30-minute inactivity rule and lists currently offline devices in the same transaction.
- **R3: Work Orders By Status:** Displays work-order totals grouped by status (`Open`, `Assigned`, `Closed`). An additional menu option filters work-order details by status and displays technician names.
- **Reading simulator:** Menu option 18 starts one cancellable background task. It waits the selected interval, generates one type-correct reading through the service/DAO workflow, saves it with threshold evaluation, prints the full device and reading IDs only after the insert succeeds, and reports the saved count when stopped. Select option 18 again (or exit with 0) to cancel and await shutdown. The menu permits only one active simulator instance.

---

## How to Run the Application

From the `IoTSmartBuilding` directory:

```bash
dotnet build
dotnet run
```

`MainModule` launches an interactive console menu with 19 options. Whenever an operation needs a database ID, it first lists eligible records with identifying details; select a listed ID or enter one manually, which is still validated against the current database records. Option 19 lists Buildings, Zones, Devices, Technicians, Threshold Rules, Readings and Work Orders. Option 18 lists devices, asks for a positive interval in seconds, and runs the simulator while the menu remains available; choose option 18 again to stop it safely.

For an energy demonstration, use option 19 to find a `Power` device and its zone, then option 5 to generate and save `kWh` readings. Use option 12 for that zone with a date range including those readings (generated readings use the current time); option 13 shows the daily zone report. Temperature-device readings are not counted as energy.

---

## How to Run Unit Tests and Coverage

From the `IoTSmartBuilding` directory:

```powershell
$env:IOTSMARTBUILDING_DATABASE = "IoTSmartBuildingDB_Test"
dotnet test .\Tests\IoTSmartBuilding.Tests.csproj --collect:"XPlat Code Coverage" --results-directory Tests\TestResults\FinalSubmissionCoverage2
Remove-Item Env:IOTSMARTBUILDING_DATABASE
```

The test assembly defaults `IOTSMARTBUILDING_DATABASE` to `IoTSmartBuildingDB_Test`, so Visual Studio Test Explorer can run the suite directly. A shell override is also accepted when you need to select another disposable test database. Provision that database from the existing ordered scripts in `Database/` before running the suite. The NUnit fixtures clean up rows they create and surface cleanup failures. Verified 21 Dec 2026 without an external environment override: **39 passed, 0 failed, 0 skipped**. Coverlet measured **75.68% line coverage (1,591/2,102)** and **69.48% branch coverage (435/626)** for the application assembly. The HTML report and text summary are in [Tests/CoverageReport](Tests/CoverageReport/); raw Cobertura data from the verified run is in `Tests\TestResults\FinalSubmissionCoverage2\<run-id>\coverage.cobertura.xml`.

---

## Function and Class Reference

The call flow is `Program.Main` → `MainModule.Run` → `ISmartBuildingService` / `SmartBuildingServiceImpl` → `ISmartBuildingDao` / `SqlSmartBuildingDao` → SQL Server. As required by Section 2.2, both service contract and service implementation are in the DAO layer. Commands are parameterized, and the connection factory stores a static connection string while each DAO instance owns and disposes its own connection; open SQL connections are not shared process-wide.

### Application entry point

- `Program.Main(string[] args)`: starts the console application by calling `MainModule.Run(args)`.
- `MainModule.Run(string[] args)`: creates the service, loops over menu input, routes each choice, handles expected application/database errors, and stops the optional simulator on exit.
- `MainModule.DisplayMenu()`: prints the numbered console menu.

### Service contract and implementation

`Dao/ISmartBuildingService.cs` declares the operations below; `Dao/SmartBuildingServiceImpl.cs` validates and orchestrates them through `ISmartBuildingDao` and `SqlSmartBuildingDao`.

| Method | Purpose |
|---|---|
| `RegisterBuilding(Building)` | Validate and register a building. |
| `RegisterZone(Zone)` | Validate and register a zone under a building. |
| `RegisterDevice(Device)` | Validate type and register a device under a zone. |
| `AddReading(Reading)` | Validate physical range, save the reading, restore online status for a recent reading, evaluate assigned thresholds and create non-duplicate alerts. |
| `GenerateSampleReadings(deviceId, numberOfReadings)` | Generate realistic Power/Temperature readings and record them. |
| `DefineThresholdRule(ThresholdRule)` | Validate rule type, units, and min/max bounds before saving. |
| `AssignThresholdRuleToDevice(deviceId, ruleId)` | Add a device/rule junction row. |
| `GetBuildings()`, `GetZones()`, `GetDevices()` | Load current database records and related names for ID selection. |
| `GetTechnicians()`, `GetAvailableTechnicians()` | List all technicians or only Active technicians with no Assigned order. |
| `GetThresholdRules()`, `GetAvailableThresholdRules(deviceId)` | List rules or active, unassigned rules matching the device metric. |
| `GetReadings()`, `GetAllWorkOrders()` | Load the records displayed by menu option 19. |
| `GetPowerReadingCount(zoneId, startDate, endDate)` | Distinguish no Power-device energy data from a genuine zero total. |
| `GetAllAlerts()` | Retrieve alerts for the console alert list. |
| `CreateWorkOrder(WorkOrder)` | Create an Open work order for a device. |
| `AssignWorkOrder(workOrderId, technicianId)` | Assign an active, unoccupied technician and change Open to Assigned. |
| `CloseWorkOrder(workOrderId)` | Close an Assigned work order and record the close time. |
| `CalculateEnergyConsumption(zoneId, startDate, endDate)` | Sum Power-device kWh readings for a zone and inclusive date range. |
| `CalculateEnergyCost(zoneId, startDate, endDate)` | Apply the two-slab tariff to the calculated energy. |
| `MarkOfflineDevices()` | Mark devices without a reading in the previous 30 minutes as Offline. |
| `GetEnergyPerZonePerDay(date)` | Return R1 daily zone-energy rows from `vw_EnergyPerZone`. |
| `GetOfflineDevices()` | Refresh BR2 inactivity status and return the current offline-device list. |
| `GetWorkOrderStatusReport()` | Return R3 counts grouped by status. |
| `GetWorkOrdersByStatus(status)` | Retrieve detail rows for a validated lifecycle status. |
| `CalculateTariff(totalKwh)` (static) | Calculate tariff without database access: first 100 kWh at Rs. 5/kWh, remainder at Rs. 8/kWh. |
| `Dispose()` | Dispose the service's DAO/connection resources. |

### DAO contract and implementation

`ISmartBuildingDao` defines database operations. `SqlSmartBuildingDao` owns a class-level instance connection obtained from the static connection factory, opens/closes it around operations, uses parameterized `SqlCommand` queries, and maps results. Alert suppression and technician assignment use serializable transactions and supporting database indexes.

DAO listing methods load Buildings, Zones, Devices, Technicians, available technicians, Threshold Rules, available rules for a device, Readings and Work Orders from SQL Server. Other operations include `RegisterBuilding`, `RegisterZone`, `RegisterDevice`, `AddReading`, rule assignment, alerts, work orders, consumption, reports and offline detection. Internal connection helpers are `OpenConnection()` and `CloseConnection()`; `Dispose()` releases the connection.

### Console menu handlers and input helpers

The choices in `DisplayMenu()` are handled by these `MainModule` methods:

| Handler | Responsibility |
|---|---|
| `HandleRegisterBuilding` | Collect building name, address, optional city; call FR1 registration. |
| `HandleRegisterZone` | Collect parent building and zone details. |
| `HandleRegisterDevice` | Collect zone, device type, serial and install date. |
| `HandleAddReading` | Select a listed device and collect a decimal value; the unit is set from the device type. |
| `HandleGenerateSampleReadings` | Select a device and save the requested number of sample readings. |
| `HandleDefineThresholdRule` | Collect metric type, bounds and unit. |
| `HandleAssignRuleToDevice` | Assign a threshold rule through the junction table. |
| `HandleViewAlerts` | Display saved alerts. |
| `HandleCreateWorkOrder` | Create an Open work order. |
| `HandleAssignWorkOrder` | Assign a technician to an Open order. |
| `HandleCloseWorkOrder` | Close an Assigned order. |
| `HandleCalculateEnergyCost` | Display energy consumption and cost for a zone/date range. |
| `HandleEnergyPerZoneReport` | Display R1. |
| `HandleOfflineDevicesReport` | Display R2. |
| `HandleWorkOrdersByStatusReport` | Display grouped R3 counts. |
| `HandleWorkOrderDetailsReport` | Filter order details by status and show the assigned technician name. |
| `HandleMarkOfflineDevices` | Run the 30-minute offline check. |
| `HandleToggleTimerSimulator`, `StopSimulator` | Select a device, start/stop the cancellable simulator and report confirmed saved readings. |
| `HandleViewAllRegisteredRecords` | Display IDs and key details grouped by entity (menu option 19). |
| `SelectRecordId` | Shared database-list selection helper; validates both listed and manually entered IDs. |

Input helpers: `ReadRequiredString`, `ReadOptionalString`, `ReadPositiveInt`, `ReadOptionalNonNegativeInt`, `ReadDecimal`, `ReadOptionalDecimal`, `ReadDate`, `ReadOptionalDate`, `ReadOptionalDateTime`, and `ReadChoice`. They prompt until a valid value is provided; optional helpers return null when the user skips the field.

### Utility and exception classes

- `PropertyReader.GetConnectionString()`: reads `ConnectionStrings:DefaultConnection` from the copied `appsettings.json` and returns a SQL Server connection string. Missing or malformed configuration errors are surfaced.
- `DbConnection.GetConnection()`: returns a new `Microsoft.Data.SqlClient.SqlConnection` using that connection string. Open the returned connection before executing commands and dispose it after use.
- `SmartBuildingException`: base project exception. Specific exceptions are `ValidationException`, `InvalidReadingException`, `DeviceOfflineException`, `DuplicateAlertException`, `TechnicianUnavailableException`, and `RecordNotFoundException`.
- `MainModule.Run` catches the specific rule/record exceptions, `ValidationException`, SQL exceptions, and unexpected exceptions and prints a user-facing message.

### Entity and report classes

The entity layer contains `Building`, `Zone`, `Device`, `Reading`, `ThresholdRule`, `Alert`, `WorkOrder`, `Technician`, `DeviceThresholdRule`, `Sensor`, `Occupancy`, `EnergyConsumption`, `EnergyPerZone`, and `WorkOrderStatusReport`. These are data holders with constructors and properties; database operations and business rules remain in the DAO/service implementation. The supplied case study does not specify occupancy persistence or valid occupancy ranges for this C# track. `DeviceThresholdRule` is the composite-key junction for the device-to-threshold-rule many-to-many relationship. `EnergyPerZone` and `WorkOrderStatusReport` are report DTOs, not database tables.

### Test coverage and test cases

`SmartBuildingTests` covers field and ID listings, physical reading bounds and unit/type matching, offline detection/recovery, alerts above and below thresholds plus five-minute suppression, technician availability and concurrent assignments, work-order lifecycle, repeated simulator database inserts/cancellation/alert processing, tariff boundaries and Power-only energy/report calculations, and missing records. `MainModuleCoverageTests` drives the menu handlers with a service proxy. SQL-backed tests use `TestFixtureScope` to create and remove test rows. A SQL Server connection and a separately provisioned test database are required.

Current NUnit test methods:

- Tariff: `CalculateTariff_WithinFirstSlab_UsesFivePerKwh`, `CalculateTariff_AtSlabBoundary_UsesFivePerKwh`, `CalculateTariff_AboveFirstSlab_UsesTwoSlabRates`, and `CalculateTariff_BoundaryAndRepresentativeValues_ReturnsExpected` (seven input cases).
- Validation: `RegisterBuilding_EmptyName_ThrowsSmartBuildingException`, `RegisterZone_EmptyName_ThrowsSmartBuildingException`, `RegisterDevice_InvalidDeviceType_ThrowsSmartBuildingException`, `AddReading_NullReading_ThrowsInvalidReadingException`, `DefineThresholdRule_MismatchedUnit_ThrowsSmartBuildingException`, `DefineThresholdRule_MinGreaterThanMax_ThrowsSmartBuildingException`, `CreateWorkOrder_EmptyDescription_ThrowsSmartBuildingException`, `CalculateEnergyCost_StartAfterEnd_ThrowsSmartBuildingException`, and `GetWorkOrdersByStatus_InvalidStatus_ThrowsSmartBuildingException`.
- Business rules and operations: existing FR1–FR5/BR1–BR4 tests plus `BR1_AddReading_PowerUnitOnTemperatureDevice_IsRejected`, `BR3_ReadingsBelowMinimumAndAboveMaximum_CreateAlertsForTheCorrectRules`, `GetRecordListings_ReturnInsertedRowsWithRelatedNames`, and `ReadingSimulator_SavesRepeatedReadingsAndStopsOnCancellation` (including SQL persistence, exact device ID, alert processing and no further saves after cancellation).
- Console coverage: `MainModuleCoverageTests.Run_ExercisesMenuHandlers` exercises the scripted menu and its handlers through a service proxy.

To regenerate coverage, run the command in the prior section, then run `reportgenerator "-reports:Tests\\TestResults\\<run-id>\\coverage.cobertura.xml" "-targetdir:Tests\\CoverageReport" "-reporttypes:Html;TextSummary"`. The HTML report and `Summary.txt` are generated under `Tests\\CoverageReport`; Cobertura XML is stored under `Tests\\TestResults\\<run-id>\\coverage.cobertura.xml`.
