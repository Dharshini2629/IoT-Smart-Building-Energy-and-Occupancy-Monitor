# IoT Smart Building Energy and Occupancy Monitor
The IoT Smart Building Energy and Occupancy Monitor is a console-based application that you will build as your final capstone project. A facility manager oversees buildings made up of zones with temperature and power-meter devices. Readings are added through a simulator, rules raise alerts, faulty devices lead to work orders, and energy use is billed by tariff slab.

## Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Architecture](#architecture)
- [Database](#database)
- [Business Rules](#business-rules)
- [Getting Started](#getting-started)
- [Testing](#testing)
- [Assumptions](#assumptions)
- [AI Usage](#ai-usage)

## Overview

Buildings waste energy, and faulty sensors often go unnoticed until occupants complain. This application supports two users:

| User | Responsibilities |
| --- | --- |
| **Facility Manager** | Manages buildings, zones and devices; reviews alerts and energy cost |
| **Technician** | Handles work orders raised for faulty devices |

The system follows a **Monitor → Detect → Act** workflow:

```mermaid
flowchart LR
    A[Device reading] --> B{Valid?}
    B -- No --> X[Rejected<br/>InvalidReadingException]
    B -- Yes --> C[(Store reading)]
    C --> D{Threshold<br/>breached?}
    D -- Yes --> E[Raise alert<br/>one per 5 min]
    D -- No --> F[Energy and reporting]
    E --> G[Work order]
    G --> H[Assign technician]
    H --> F
```

## Features

| Ref | Capability |
| --- | --- |
| FR1 | Register buildings, zones and devices |
| FR2 | Add sensor readings, with a simulator that generates sample readings |
| FR3 | Define threshold rules and raise alerts on breaches |
| FR4 | Create work orders for faulty devices, assign technicians and close orders |
| FR5 | Calculate energy consumption and cost per zone |

| Report | Description |
| --- | --- |
| R1 | Energy used per zone per day |
| R2 | Devices that are currently offline |
| R3 | Work orders by status |

## Architecture

The application is split into layers with a single responsibility each. Entities hold data only; business rules live in the service layer; all SQL is parameterised.

| Layer | Responsibility |
| --- | --- |
| `Main` | `MainModule`: menu-driven console, input validation, exception handling |
| `Services` | Business rules, validation and tariff calculation |
| `Dao` | Data access with parameterised ADO.NET queries |
| `Entity` | Data models |
| `Exceptions` | User-defined exceptions |
| `Util` | Configuration reader and database connection |
| `Tests` | xUnit tests |

![Project structure](docs/images/project-structure.png)

**Stack:** C# / .NET 10 · Microsoft SQL Server (T-SQL) · ADO.NET (`Microsoft.Data.SqlClient`) · xUnit

## Database

The schema is normalised to Third Normal Form with eight entities: Building, Zone, Device, Reading, Threshold Rule, Alert, Work Order and Technician. Devices and threshold rules are linked many-to-many through a junction table.

![ER diagram](docs/images/er-diagram.png)

## Business Rules

| ID | Rule |
| --- | --- |
| BR1 | Readings outside the physically possible range are rejected (temperature −50 to 100 °C, power 0 to 100,000 kWh). |
| BR2 | A device with no reading for 30 minutes is marked Offline. |
| BR3 | Repeated breaches of the same rule within five minutes raise only one alert. |
| BR4 | A work order can only be assigned to an available technician. |

**Work order lifecycle:** `Open → In Progress → Closed`

**Energy tariff (two slabs):**

| Consumption | Rate |
| --- | --- |
| First 100 kWh | ₹5 / kWh |
| Above 100 kWh | ₹8 / kWh |

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Microsoft SQL Server and SSMS

### Installation

```bash
git clone https://github.com/Dharshini2629/IoT-Smart-Building-Energy-and-Occupancy-Monitor.git
cd IoT-Smart-Building-Energy-and-Occupancy-Monitor
```

### Database setup

1. Create a database named `IoTSmartBuildingDB`.
2. Run the script in the `SQl` folder against it in SSMS.

### Configuration

Set your server, database name and credentials in `appsettings.json`. Credentials are read from this file only and are never hard-coded.

### Run

```bash
dotnet run --project IoTSmartBuilding
```

The menu offers every feature and report and runs until you choose Exit. Invalid input and rule violations produce clear messages instead of errors.

## Testing

```bash
dotnet test
```

23 xUnit tests cover the business rules, work order lifecycle, tariff calculation, reports, not-found exceptions and input validation.

Generate a coverage report:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

![Code coverage](docs/images/coverage-report.png)

## Assumptions

- Temperature is measured in °C and power in kWh.
- A reading that breaches a rule is still saved; only the duplicate alert is suppressed.
- An available technician is Active and has no other work order in progress.
- Zone energy cost is calculated on the zone's total consumption using the two-slab tariff.

## AI Usage

An AI assistant was used to help draft this README. All project code has been reviewed and can be explained by the author.

---

Developed as a capstone project for Hexaware Technologies employee training.
