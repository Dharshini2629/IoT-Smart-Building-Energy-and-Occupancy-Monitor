using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using IoTSmartBuilding.Dao;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;

namespace IoTSmartBuilding.Main
{
    public class MainModule
    {
        private static readonly object _consoleOutputLock = new object();
        private static ReadingSimulator? _simulator;

        public static void Run(string[] args)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Run(args, service);
        }

        public static void Run(string[] args, ISmartBuildingService service)
        {
            if (service == null)
                throw new ArgumentNullException(nameof(service));

            bool running = true;

            while (running)
            {
                DisplayMenu();
                Console.Write("Enter your choice: ");
                string? choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                if (string.IsNullOrEmpty(choice))
                {
                    Console.WriteLine("Please enter a valid menu option.");
                    continue;
                }

                try
                {
                    switch (choice)
                    {
                        case "1":
                            HandleRegisterBuilding(service);
                            break;
                        case "2":
                            HandleRegisterZone(service);
                            break;
                        case "3":
                            HandleRegisterDevice(service);
                            break;
                        case "4":
                            HandleAddReading(service);
                            break;
                        case "5":
                            HandleGenerateSampleReadings(service);
                            break;
                        case "6":
                            HandleDefineThresholdRule(service);
                            break;
                        case "7":
                            HandleAssignRuleToDevice(service);
                            break;
                        case "8":
                            HandleViewAlerts(service);
                            break;
                        case "9":
                            HandleCreateWorkOrder(service);
                            break;
                        case "10":
                            HandleAssignWorkOrder(service);
                            break;
                        case "11":
                            HandleCloseWorkOrder(service);
                            break;
                        case "12":
                            HandleCalculateEnergyCost(service);
                            break;
                        case "13":
                            HandleEnergyPerZoneReport(service);
                            break;
                        case "14":
                            HandleOfflineDevicesReport(service);
                            break;
                        case "15":
                            HandleWorkOrdersByStatusReport(service);
                            break;
                        case "16":
                            HandleWorkOrderDetailsReport(service);
                            break;
                        case "17":
                            HandleMarkOfflineDevices(service);
                            break;
                        case "18":
                            HandleToggleTimerSimulator(service);
                            break;
                        case "19":
                            HandleViewAllRegisteredRecords(service);
                            break;
                        case "0":
                            StopSimulator();
                            running = false;
                            Console.WriteLine("Exiting IoT Smart Building Energy Monitor. Goodbye!");
                            break;
                        default:
                            Console.WriteLine("Invalid selection. Please choose an option between 0 and 19.");
                            break;
                    }
                }
                catch (InvalidReadingException ex)
                {
                    Console.WriteLine("Invalid Reading: " + ex.Message);
                }
                catch (DeviceOfflineException ex)
                {
                    Console.WriteLine("Device Offline: " + ex.Message);
                }
                catch (DuplicateAlertException ex)
                {
                    Console.WriteLine("Duplicate Alert: " + ex.Message);
                }
                catch (TechnicianUnavailableException ex)
                {
                    Console.WriteLine("Technician Unavailable: " + ex.Message);
                }
                catch (RecordNotFoundException ex)
                {
                    Console.WriteLine("Record Not Found: " + ex.Message);
                }
                catch (ValidationException ex)
                {
                    Console.WriteLine("Invalid Input: " + ex.Message);
                }
                catch (SmartBuildingException ex)
                {
                    Console.WriteLine("Business Rule Error: " + ex.Message);
                }
                catch (SqlException ex)
                {
                    Console.WriteLine("Database Error: " + ex.Message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Unexpected Error: " + ex.Message);
                }
            }
        }

        private static void DisplayMenu()
        {
            lock (_consoleOutputLock)
            {
                Console.WriteLine();
                Console.WriteLine("=========================================");
                Console.WriteLine(" IoT SMART BUILDING ENERGY MONITOR");
                Console.WriteLine("=========================================");
                Console.WriteLine("1. Register Building");
                Console.WriteLine("2. Register Zone");
                Console.WriteLine("3. Register Device");
                Console.WriteLine();
                Console.WriteLine("4. Add Sensor Reading");
                Console.WriteLine("5. Generate Sample Readings");
                Console.WriteLine();
                Console.WriteLine("6. Define Threshold Rule");
                Console.WriteLine("7. Assign Rule to Device");
                Console.WriteLine("8. View Alerts");
                Console.WriteLine();
                Console.WriteLine("9. Create Work Order");
                Console.WriteLine("10. Assign Work Order");
                Console.WriteLine("11. Close Work Order");
                Console.WriteLine();
                Console.WriteLine("12. Calculate Energy Cost");
                Console.WriteLine();
                Console.WriteLine("13. Report: Energy Per Zone Per Day");
                Console.WriteLine("14. Report: Offline Devices");
                Console.WriteLine("15. Report: Work Orders By Status (counts)");
                Console.WriteLine("16. Work Order Details by Status (includes technician)");
                Console.WriteLine();
                Console.WriteLine("17. Mark Offline Devices");
                Console.WriteLine($"18. {(_simulator != null ? "Stop" : "Start")} Timer Reading Simulator");
                Console.WriteLine("19. View All Registered Records / IDs");
                Console.WriteLine();
                Console.WriteLine("0. Exit");
                Console.WriteLine("=========================================");
            }
        }

        // ---------------------------------------------------------
        // MENU HANDLERS
        // ---------------------------------------------------------

        private static void HandleRegisterBuilding(ISmartBuildingService service)
        {
            string name = ReadRequiredString("Building Name: ");
            string address = ReadRequiredString("Address: ");
            string? city = ReadOptionalString("City (optional): ");

            Building building = new Building(0, name, address, city, null);
            int buildingId = service.RegisterBuilding(building);
            Console.WriteLine($"Building registered successfully with ID: {buildingId}");
        }

        private static void HandleRegisterZone(ISmartBuildingService service)
        {
            int? selectedBuildingId = SelectRecordId("buildings", "Building ID", service.GetBuildings(),
                building => building.BuildingId,
                building => Console.WriteLine($"  [{building.BuildingId}] {building.BuildingName} | City: {building.City ?? "-"}"));
            if (!selectedBuildingId.HasValue)
                return;

            int buildingId = selectedBuildingId.Value;
            string zoneName = ReadRequiredString("Zone Name: ");
            int? floorNumber = ReadOptionalNonNegativeInt("Floor Number (optional, press Enter to skip): ");

            Zone zone = new Zone(0, buildingId, zoneName, floorNumber, null);
            int zoneId = service.RegisterZone(zone);
            Console.WriteLine($"Zone registered successfully with ID: {zoneId}");
        }

        private static void HandleRegisterDevice(ISmartBuildingService service)
        {
            int? selectedZoneId = SelectRecordId("zones", "Zone ID", service.GetZones(),
                zone => zone.ZoneId,
                zone => Console.WriteLine($"  [{zone.ZoneId}] {zone.ZoneName} | Building: {zone.BuildingName} (ID {zone.BuildingId})"));
            if (!selectedZoneId.HasValue)
                return;

            int zoneId = selectedZoneId.Value;
            string deviceName = ReadRequiredString("Device Name: ");
            string deviceType = ReadChoice("Device Type (Power/Temperature): ", "Power", "Temperature");
            string serialNumber = ReadRequiredString("Serial Number: ");
            DateTime? installDate = ReadOptionalDate("Installation Date (yyyy-MM-dd, optional): ");

            Device device = new Device(0, zoneId, deviceName, deviceType, serialNumber, null, installDate);
            int deviceId = service.RegisterDevice(device);
            Console.WriteLine($"Device registered successfully with ID: {deviceId}");
        }

        private static void HandleAddReading(ISmartBuildingService service)
        {
            List<Device> devices = service.GetDevices();
            int? selectedDeviceId = SelectRecordId("devices", "Device ID", devices, device => device.DeviceId,
                DisplayDevice);
            if (!selectedDeviceId.HasValue)
                return;

            Device selectedDevice = devices.Single(device => device.DeviceId == selectedDeviceId.Value);
            int deviceId = selectedDeviceId.Value;
            decimal value = ReadDecimal("Reading Value: ");
            string unit = selectedDevice.DeviceType.Equals("Power", StringComparison.OrdinalIgnoreCase) ? "kWh" : "Celsius";
            Console.WriteLine($"Reading unit for this device: {unit}");
            DateTime? readingTime = ReadOptionalDateTime("Reading Time (yyyy-MM-dd HH:mm, press Enter for now): ");

            Reading reading = new Reading(0, deviceId, value, unit, readingTime);
            int readingId = service.AddReading(reading);
            Console.WriteLine($"Reading recorded successfully with ID: {readingId}");
        }

        private static void HandleGenerateSampleReadings(ISmartBuildingService service)
        {
            int? selectedDeviceId = SelectRecordId("devices", "Device ID", service.GetDevices(),
                device => device.DeviceId, DisplayDevice);
            if (!selectedDeviceId.HasValue)
                return;

            int deviceId = selectedDeviceId.Value;
            int count = ReadPositiveInt("Number of sample readings (1-100): ");

            List<Reading> generated = service.GenerateSampleReadings(deviceId, count);
            Console.WriteLine($"Generated {generated.Count} sample reading(s) for Device ID {deviceId}:");
            foreach (Reading r in generated)
            {
                Console.WriteLine($"  Reading #{r.ReadingId}: {r.ReadingValue} {r.Unit} at {r.ReadingTime:yyyy-MM-dd HH:mm:ss}");
            }
        }

        private static void HandleDefineThresholdRule(ISmartBuildingService service)
        {
            string ruleName = ReadRequiredString("Rule Name: ");
            string metricType = ReadChoice("Metric Type (Power/Temperature): ", "Power", "Temperature");
            decimal? minValue = ReadOptionalDecimal("Minimum Value (press Enter to skip): ");
            decimal? maxValue = ReadOptionalDecimal("Maximum Value (press Enter to skip): ");
            string defaultUnit = metricType == "Temperature" ? "Celsius" : "kWh";
            string unit = ReadChoice($"Unit ({defaultUnit}): ", "Celsius", "kWh");

            ThresholdRule rule = new ThresholdRule(0, ruleName, metricType, minValue, maxValue, unit, "Active");
            int ruleId = service.DefineThresholdRule(rule);
            Console.WriteLine($"Threshold rule defined successfully with ID: {ruleId}");
        }

        private static void HandleAssignRuleToDevice(ISmartBuildingService service)
        {
            int? deviceId = SelectRecordId("devices", "Device ID", service.GetDevices(),
                device => device.DeviceId, DisplayDevice);
            if (!deviceId.HasValue)
                return;

            List<ThresholdRule> rules = service.GetAvailableThresholdRules(deviceId.Value);
            int? ruleId = SelectRecordId("active threshold rules", "Rule ID", rules, rule => rule.RuleId,
                rule => Console.WriteLine($"  [{rule.RuleId}] {rule.RuleName} | {rule.MetricType} | " +
                    $"Min: {rule.MinimumValue?.ToString(CultureInfo.InvariantCulture) ?? "-"} | " +
                    $"Max: {rule.MaximumValue?.ToString(CultureInfo.InvariantCulture) ?? "-"} {rule.Unit}"));
            if (!ruleId.HasValue)
                return;

            service.AssignThresholdRuleToDevice(deviceId.Value, ruleId.Value);
            Console.WriteLine($"Rule {ruleId} assigned to Device {deviceId} successfully.");
        }

        private static void HandleViewAlerts(ISmartBuildingService service)
        {
            List<Alert> alerts = service.GetAllAlerts();
            if (alerts.Count == 0)
            {
                Console.WriteLine("No alerts found.");
                return;
            }

            Console.WriteLine("Alerts:");
            foreach (Alert alert in alerts)
            {
                Console.WriteLine(
                    $"  [#{alert.AlertId}] Device: {alert.DeviceId} | Rule: {alert.RuleId?.ToString() ?? "-"} | " +
                    $"Severity: {alert.Severity} | Status: {alert.AlertStatus ?? "Open"} | " +
                    $"Time: {alert.CreatedAt:yyyy-MM-dd HH:mm:ss} | {alert.AlertMessage}"
                );
            }
        }

        private static void HandleCreateWorkOrder(ISmartBuildingService service)
        {
            int? deviceId = SelectRecordId("devices", "Device ID", service.GetDevices(),
                device => device.DeviceId, DisplayDevice);
            if (!deviceId.HasValue)
                return;

            string description = ReadRequiredString("Issue Description: ");
            WorkOrder workOrder = new WorkOrder(0, deviceId.Value, null, description, null, null, null);
            int workOrderId = service.CreateWorkOrder(workOrder);
            Console.WriteLine($"Work order created successfully with ID: {workOrderId} (Status: Open)");
        }

        private static void HandleAssignWorkOrder(ISmartBuildingService service)
        {
            int? workOrderId = SelectRecordId("open work orders", "Work Order ID",
                service.GetWorkOrdersByStatus("Open"), order => order.WorkOrderId,
                order => Console.WriteLine($"  [{order.WorkOrderId}] {order.DeviceName} (Device {order.DeviceId}) | {order.IssueDescription}"));
            if (!workOrderId.HasValue)
                return;

            int? technicianId = SelectRecordId("eligible Active technicians", "Technician ID",
                service.GetAvailableTechnicians(), technician => technician.TechnicianId,
                technician => Console.WriteLine($"  [{technician.TechnicianId}] {technician.TechnicianName} | {technician.Specialization ?? "-"}"));
            if (!technicianId.HasValue)
                return;

            service.AssignWorkOrder(workOrderId.Value, technicianId.Value);
            Console.WriteLine($"Work order {workOrderId.Value} assigned to Technician {technicianId.Value} (Status: Assigned).");
        }

        private static void HandleCloseWorkOrder(ISmartBuildingService service)
        {
            int? workOrderId = SelectRecordId("assigned work orders", "Work Order ID",
                service.GetWorkOrdersByStatus("Assigned"), order => order.WorkOrderId,
                order => Console.WriteLine($"  [{order.WorkOrderId}] {order.DeviceName} (Device {order.DeviceId}) | " +
                    $"Technician: {order.TechnicianName ?? "-"} (ID {order.TechnicianId?.ToString() ?? "-"})"));
            if (!workOrderId.HasValue)
                return;

            service.CloseWorkOrder(workOrderId.Value);
            Console.WriteLine($"Work order {workOrderId.Value} closed successfully.");
        }

        private static void HandleCalculateEnergyCost(ISmartBuildingService service)
        {
            int? zoneId = SelectRecordId("zones", "Zone ID", service.GetZones(),
                zone => zone.ZoneId,
                zone => Console.WriteLine($"  [{zone.ZoneId}] {zone.ZoneName} | Building: {zone.BuildingName}"));
            if (!zoneId.HasValue)
                return;

            DateTime startDate = ReadDate("Start Date (yyyy-MM-dd): ");
            DateTime endDate = ReadDate("End Date (yyyy-MM-dd): ");
            int readingCount = service.GetPowerReadingCount(zoneId.Value, startDate, endDate);
            if (readingCount == 0)
            {
                Console.WriteLine($"No Power-device kWh readings found for Zone {zoneId.Value} in the selected date range.");
                return;
            }

            decimal consumption = service.CalculateEnergyConsumption(zoneId.Value, startDate, endDate);
            decimal totalCost = service.CalculateEnergyCost(zoneId.Value, startDate, endDate);
            Console.WriteLine($"Energy consumed: {consumption:F2} kWh");
            Console.WriteLine($"Total energy cost for Zone {zoneId.Value} ({startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}): Rs. {totalCost:F2}");
        }

        private static void HandleEnergyPerZoneReport(ISmartBuildingService service)
        {
            DateTime date = ReadDate("Report Date (yyyy-MM-dd): ");
            List<EnergyPerZone> rows = service.GetEnergyPerZonePerDay(date);

            if (rows.Count == 0)
            {
                Console.WriteLine($"No power consumption data found for {date:yyyy-MM-dd}.");
                return;
            }

            Console.WriteLine($"Energy Used Per Zone on {date:yyyy-MM-dd}:");
            foreach (EnergyPerZone row in rows)
            {
                Console.WriteLine(
                    $"  Building: {row.BuildingName} | Zone: {row.ZoneName} | " +
                    $"Total Energy: {row.TotalEnergy ?? 0m:F2} kWh"
                );
            }
        }

        private static void HandleOfflineDevicesReport(ISmartBuildingService service)
        {
            List<Device> devices = service.GetOfflineDevices();
            if (devices.Count == 0)
            {
                Console.WriteLine("No offline devices found.");
                return;
            }

            Console.WriteLine("Offline Devices:");
            foreach (Device d in devices)
            {
                Console.WriteLine(
                    $"  [#{d.DeviceId}] {d.DeviceName} ({d.DeviceType}) | Serial: {d.SerialNumber} | " +
                    $"Zone: {d.ZoneName ?? d.ZoneId.ToString()} | Status: {d.DeviceStatus}"
                );
            }
        }

        private static void HandleWorkOrdersByStatusReport(ISmartBuildingService service)
        {
            List<WorkOrderStatusReport> report = service.GetWorkOrderStatusReport();
            if (report.Count == 0)
            {
                Console.WriteLine("No work orders found.");
                return;
            }

            Console.WriteLine("Work Orders by Status:");
            foreach (WorkOrderStatusReport row in report)
            {
                Console.WriteLine($"  {row.Status}: {row.TotalCount}");
            }
        }

        private static void HandleWorkOrderDetailsReport(ISmartBuildingService service)
        {
            string status = ReadChoice("Work order status (Open/Assigned/Closed): ", "Open", "Assigned", "Closed");
            List<WorkOrder> workOrders = service.GetWorkOrdersByStatus(status);
            if (workOrders.Count == 0)
            {
                Console.WriteLine($"No {status} work orders found.");
                return;
            }

            foreach (WorkOrder order in workOrders)
            {
                Console.WriteLine($"  #{order.WorkOrderId} | Device: {order.DeviceName ?? order.DeviceId.ToString()} (ID {order.DeviceId}) | " +
                    $"Status: {order.WorkOrderStatus} | Technician: {order.TechnicianName ?? "Unassigned"} | Issue: {order.IssueDescription}");
            }
        }

        private static void HandleMarkOfflineDevices(ISmartBuildingService service)
        {
            int affected = service.MarkOfflineDevices();
            Console.WriteLine($"{affected} device(s) marked as Offline due to inactivity (30 minutes or more).");
        }

            // ---------------------------------------------------------
        // BACKGROUND READING SIMULATOR
        // ---------------------------------------------------------

        private static void HandleToggleTimerSimulator(ISmartBuildingService service)
        {
            if (_simulator != null)
            {
                StopSimulator();
                return;
            }

            int? deviceId = SelectRecordId("devices", "Device ID to simulate", service.GetDevices(),
                device => device.DeviceId, DisplayDevice);
            if (!deviceId.HasValue)
                return;

            int intervalSeconds = ReadPositiveInt("Interval in seconds: ");
            while (intervalSeconds > TimeSpan.FromMilliseconds(int.MaxValue).TotalSeconds)
            {
                Console.WriteLine("Interval exceeds the supported timer range. Enter a smaller positive number of seconds.");
                intervalSeconds = ReadPositiveInt("Interval in seconds: ");
            }

            ReadingSimulator simulator = new ReadingSimulator(
                () => new SmartBuildingServiceImpl(), deviceId.Value, intervalSeconds);
            simulator.Start(
                reading =>
                {
                    lock (_consoleOutputLock)
                    {
                        Console.WriteLine($"\n[Simulator] Device ID: {reading.DeviceId} | {reading.ReadingValue} {reading.Unit} | " +
                            $"{reading.ReadingTime:yyyy-MM-dd HH:mm:ss} | Reading ID: {reading.ReadingId} | Saved successfully.");
                    }
                },
                error =>
                {
                    lock (_consoleOutputLock)
                    {
                        Console.WriteLine($"\n[Simulator Error] No reading success reported: {error.Message}");
                    }
                });

            _simulator = simulator;
            Console.WriteLine($"Timer reading simulator started for Device ID {deviceId.Value} every {intervalSeconds}s.");
            Console.WriteLine("Simulator running. Select option 18 again to stop it safely.");
        }

        private static void StopSimulator()
        {
            ReadingSimulator? simulator = _simulator;
            if (simulator == null)
                return;

            _simulator = null;
            simulator.StopAsync().GetAwaiter().GetResult();
            int savedCount = simulator.SavedReadingCount;
            simulator.Dispose();
            Console.WriteLine($"Timer reading simulator stopped. {savedCount} reading(s) saved to SQL Server.");
        }

        private static int? SelectRecordId<T>(string entityName, string idLabel, IReadOnlyList<T> records,
            Func<T, int> getId, Action<T> displayRecord)
        {
            if (records.Count == 0)
            {
                Console.WriteLine($"No {entityName} are available.");
                return null;
            }

            Console.WriteLine($"Available {entityName}:");
            foreach (T record in records)
                displayRecord(record);

            while (true)
            {
                Console.Write($"{idLabel} (enter an ID or M to type it manually): ");
                string? input = Console.ReadLine()?.Trim();
                if (string.Equals(input, "M", StringComparison.OrdinalIgnoreCase))
                    input = ReadRequiredString($"Enter {idLabel}: ");

                if (int.TryParse(input, out int selectedId) && selectedId > 0 &&
                    records.Any(record => getId(record) == selectedId))
                    return selectedId;

                Console.WriteLine($"That {idLabel} is not in the current {entityName} list. Select a listed ID.");
            }
        }

        private static void DisplayDevice(Device device)
        {
            Console.WriteLine($"  [{device.DeviceId}] {device.DeviceName} | {device.DeviceType} | " +
                $"Zone: {device.ZoneName} | Status: {device.DeviceStatus}");
        }

        private static void HandleViewAllRegisteredRecords(ISmartBuildingService service)
        {
            Console.WriteLine("\n=== Buildings ===");
            PrintRecords(service.GetBuildings(), building =>
                Console.WriteLine($"  [{building.BuildingId}] {building.BuildingName} | City: {building.City ?? "-"} | {building.Address}"));

            Console.WriteLine("\n=== Zones ===");
            PrintRecords(service.GetZones(), zone =>
                Console.WriteLine($"  [{zone.ZoneId}] {zone.ZoneName} | Building: {zone.BuildingName} (ID {zone.BuildingId}) | Floor: {zone.FloorNumber?.ToString() ?? "-"}"));

            Console.WriteLine("\n=== Devices ===");
            PrintRecords(service.GetDevices(), DisplayDevice);

            Console.WriteLine("\n=== Technicians ===");
            PrintRecords(service.GetTechnicians(), technician =>
                Console.WriteLine($"  [{technician.TechnicianId}] {technician.TechnicianName} | {technician.TechnicianStatus} | {technician.Specialization ?? "-"}"));

            Console.WriteLine("\n=== Threshold Rules ===");
            PrintRecords(service.GetThresholdRules(), rule =>
                Console.WriteLine($"  [{rule.RuleId}] {rule.RuleName} | {rule.MetricType} | Min: {rule.MinimumValue?.ToString(CultureInfo.InvariantCulture) ?? "-"} | Max: {rule.MaximumValue?.ToString(CultureInfo.InvariantCulture) ?? "-"} {rule.Unit} | {rule.RuleStatus}"));

            Console.WriteLine("\n=== Readings ===");
            PrintRecords(service.GetReadings(), reading =>
                Console.WriteLine($"  [{reading.ReadingId}] Device: {reading.DeviceName} (ID {reading.DeviceId}) | {reading.ReadingValue} {reading.Unit} | {reading.ReadingTime:yyyy-MM-dd HH:mm:ss}"));

            Console.WriteLine("\n=== Work Orders ===");
            PrintRecords(service.GetAllWorkOrders(), order =>
                Console.WriteLine($"  [{order.WorkOrderId}] {order.WorkOrderStatus} | Device: {order.DeviceName} (ID {order.DeviceId}) | Technician: {order.TechnicianName ?? "Unassigned"} | {order.IssueDescription}"));
        }

        private static void PrintRecords<T>(IReadOnlyList<T> records, Action<T> displayRecord)
        {
            if (records.Count == 0)
            {
                Console.WriteLine("  No records found.");
                return;
            }

            foreach (T record in records)
                displayRecord(record);
        }

        // ---------------------------------------------------------
        // INPUT VALIDATION HELPERS
        // ---------------------------------------------------------

        private static string ReadRequiredString(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(input))
                    return input;

                Console.WriteLine("Input cannot be empty. Please try again.");
            }
        }

        private static string? ReadOptionalString(string prompt)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim();
            return string.IsNullOrWhiteSpace(input) ? null : input;
        }

        private static int ReadPositiveInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (int.TryParse(input, out int value) && value > 0)
                    return value;

                Console.WriteLine("Please enter a valid positive whole number.");
            }
        }

        private static int? ReadOptionalNonNegativeInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (int.TryParse(input, out int value) && value >= 0)
                    return value;

                Console.WriteLine("Please enter a valid non-negative whole number, or press Enter to skip.");
            }
        }

        private static decimal ReadDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) ||
                    decimal.TryParse(input, out value))
                {
                    return value;
                }

                Console.WriteLine("Please enter a valid decimal number.");
            }
        }

        private static decimal? ReadOptionalDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) ||
                    decimal.TryParse(input, out value))
                {
                    return value;
                }

                Console.WriteLine("Please enter a valid decimal number, or press Enter to skip.");
            }
        }

        private static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (DateTime.TryParse(input, out DateTime value))
                    return value.Date;

                Console.WriteLine("Invalid date format. Please use yyyy-MM-dd.");
            }
        }

        private static DateTime? ReadOptionalDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (DateTime.TryParse(input, out DateTime value))
                    return value.Date;

                Console.WriteLine("Invalid date format. Use yyyy-MM-dd or press Enter to skip.");
            }
        }

        private static DateTime? ReadOptionalDateTime(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (DateTime.TryParse(input, out DateTime value))
                    return value;

                Console.WriteLine("Invalid date/time format. Use yyyy-MM-dd HH:mm or press Enter to skip.");
            }
        }

        private static string ReadChoice(string prompt, params string[] allowedValues)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                foreach (string allowed in allowedValues)
                {
                    if (string.Equals(input, allowed, StringComparison.OrdinalIgnoreCase))
                        return allowed;
                }

                Console.WriteLine($"Invalid option. Allowed values: {string.Join(", ", allowedValues)}.");
            }
        }
    }
}





