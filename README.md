# IoT Smart Building Energy and Occupancy Monitor

The IoT Smart Building Energy and Occupancy Monitor is a console-based application that you will build as your final capstone project. A facility manager oversees buildings made up of zones with temperature and power-meter devices. Readings are added through a simulator, rules raise alerts, faulty devices lead to work orders, and energy use is billed by tariff slab.

Built with C# (.NET 10) and Microsoft SQL Server.

## Features

- **FR1** – Register buildings, zones and devices
- **FR2** – Add sensor readings, with a simulator that generates sample readings
- **FR3** – Define threshold rules and raise alerts when readings breach them
- **FR4** – Create work orders for faulty devices, assign technicians and close the orders
- **FR5** – Calculate energy consumption and cost per zone

**Reports**

- **R1** – Energy used per zone per day
- **R2** – Devices that are currently offline
- **R3** – Work orders by status

## Tech Stack

- C# on .NET 10
- Microsoft SQL Server (T-SQL), managed with SSMS
- ADO.NET with `Microsoft.Data.SqlClient`
- xUnit for unit testing

## Project Structure

![Project file structure](docs/images/project-structure.png)

The application uses a layered design:

- **Entity** – data models
- **Dao** – service interface and SQL Server implementation (parameterised queries)
- **Exceptions** – user-defined exceptions
- **Util** – property reader and database connection
- **Main** – `MainModule`, the menu-driven console application
- **Tests** – xUnit test project

## Database Design

The schema is in Third Normal Form and contains eight entities: Building, Zone, Device, Reading, Threshold Rule, Alert, Work Order and Technician. Devices and threshold rules have a many-to-many relationship, implemented through the `Device Threshold Rule` junction table.

![ER diagram](docs/images/er-diagram.png)

## Business Rules

| Rule | Description |
| --- | --- |
| BR1 | Readings outside the physically possible range are rejected (temperature −50 to 100 °C, power 0 to 100,000 kWh). |
| BR2 | A device with no reading for 30 minutes is marked Offline. |
| BR3 | Repeated breaches of the same rule within five minutes raise only one alert. |
| BR4 | A work order can only be assigned to an available technician. |

Work orders move through **Open → In Progress → Closed**.

Energy cost uses a two-slab tariff: ₹5 per kWh for the first 100 kWh and ₹8 per kWh above that.

## Setup

**Prerequisites:** .NET 10 SDK, Microsoft SQL Server, SSMS.

1. Clone the repository.

   ```bash
   git clone https://github.com/Dharshini2629/IoT-Smart-Building-Energy-and-Occupancy-Monitor.git
   ```

2. Create the database `IoTSmartBuildingDB` and run the SQL script in the `SQl` folder in SSMS.

3. Update the connection settings in `appsettings.json` with your server, database name and credentials.

## Running the Application

```bash
dotnet run --project IoTSmartBuilding
```

The application shows a menu with an option for every feature and report, and runs until you choose Exit. Invalid input and rule violations are handled with clear messages.

## Running the Tests

```bash
dotnet test
```

The project includes 23 xUnit tests covering the business rules, work order lifecycle, tariff calculation, reports, not-found exceptions and input validation.

### Code Coverage

```bash
dotnet test --collect:"XPlat Code Coverage"
```

![Code coverage report](docs/images/coverage-report.png)

## Assumptions

- Temperature readings are in °C and power readings are in kWh.
- A reading that breaches a rule is still saved; only the duplicate alert is suppressed.
- An available technician is one who is Active and has no other work order in progress.
- Energy cost per zone is calculated on the zone's total consumption using the two-slab tariff.

## AI Assistance

An AI assistant was used to help draft this README. I have reviewed all of the project's code and can explain every part of it.
