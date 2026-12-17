using System;
using System.Collections.Generic;
using System.Globalization;
using System.Timers;
using Microsoft.Data.SqlClient;
using IoTSmartBuilding.Services;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;

namespace IoTSmartBuilding.Main
{
    public class MainModule
    {
        private static System.Timers.Timer? _simulatorTimer;
        private static readonly object _simulatorLock = new object();
        private static int _simulatorDeviceId;

        public static void Run(string[] args)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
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
                            HandleMarkOfflineDevices(service);
                            break;
                        case "17":
                            HandleToggleTimerSimulator();
                            break;
                        case "0":
                            StopSimulator();
                            running = false;
                            Console.WriteLine("Exiting IoT Smart Building Energy Monitor. Goodbye!");
                            break;
                        default:
                            Console.WriteLine("Invalid selection. Please choose an option between 0 and 17.");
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
            Console.WriteLine("15. Report: Work Orders By Status");
            Console.WriteLine();
            Console.WriteLine("16. Mark Offline Devices");
            Console.WriteLine($"17. {(_simulatorTimer != null ? "Stop" : "Start")} Timer Reading Simulator");
            Console.WriteLine();
            Console.WriteLine("0. Exit");
            Console.WriteLine("=========================================");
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
            int buildingId = ReadPositiveInt("Building ID: ");
            string zoneName = ReadRequiredString("Zone Name: ");
            int? floorNumber = ReadOptionalNonNegativeInt("Floor Number (optional, press Enter to skip): ");

            Zone zone = new Zone(0, buildingId, zoneName, floorNumber, null);
            int zoneId = service.RegisterZone(zone);
            Console.WriteLine($"Zone registered successfully with ID: {zoneId}");
        }

        private static void HandleRegisterDevice(ISmartBuildingService service)
        {
            int zoneId = ReadPositiveInt("Zone ID: ");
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
            int deviceId = ReadPositiveInt("Device ID: ");
            decimal value = ReadDecimal("Reading Value: ");
            string unit = ReadChoice("Unit (Celsius/kWh): ", "Celsius", "kWh");
            DateTime? readingTime = ReadOptionalDateTime("Reading Time (yyyy-MM-dd HH:mm, press Enter for now): ");

            Reading reading = new Reading(0, deviceId, value, unit, readingTime);
            int readingId = service.AddReading(reading);
            Console.WriteLine($"Reading recorded successfully with ID: {readingId}");
        }

        private static void HandleGenerateSampleReadings(ISmartBuildingService service)
        {
            int deviceId = ReadPositiveInt("Device ID: ");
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
            int deviceId = ReadPositiveInt("Device ID: ");
            int ruleId = ReadPositiveInt("Rule ID: ");

            service.AssignThresholdRuleToDevice(deviceId, ruleId);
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
            int deviceId = ReadPositiveInt("Device ID: ");
            string description = ReadRequiredString("Issue Description: ");

            WorkOrder workOrder = new WorkOrder(0, deviceId, null, description, null, null, null);
            int workOrderId = service.CreateWorkOrder(workOrder);
            Console.WriteLine($"Work order created successfully with ID: {workOrderId} (Status: Open)");
        }

        private static void HandleAssignWorkOrder(ISmartBuildingService service)
        {
            int workOrderId = ReadPositiveInt("Work Order ID: ");
            int technicianId = ReadPositiveInt("Technician ID: ");

            service.AssignWorkOrder(workOrderId, technicianId);
            Console.WriteLine($"Work order {workOrderId} assigned to Technician {technicianId} (Status: Assigned).");
        }

        private static void HandleCloseWorkOrder(ISmartBuildingService service)
        {
            int workOrderId = ReadPositiveInt("Work Order ID: ");

            service.CloseWorkOrder(workOrderId);
            Console.WriteLine($"Work order {workOrderId} closed successfully.");
        }

        private static void HandleCalculateEnergyCost(ISmartBuildingService service)
        {
            int zoneId = ReadPositiveInt("Zone ID: ");
            DateTime startDate = ReadDate("Start Date (yyyy-MM-dd): ");
            DateTime endDate = ReadDate("End Date (yyyy-MM-dd): ");

            decimal consumption = service.CalculateEnergyConsumption(zoneId, startDate, endDate);
            decimal totalCost = service.CalculateEnergyCost(zoneId, startDate, endDate);
            Console.WriteLine($"Energy consumed: {consumption:F2} kWh");
            Console.WriteLine($"Total energy cost for Zone {zoneId} ({startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}): Rs. {totalCost:F2}");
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
                    $"Zone: {d.ZoneId} | Status: {d.DeviceStatus}"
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

        private static void HandleMarkOfflineDevices(ISmartBuildingService service)
        {
            int affected = service.MarkOfflineDevices();
            Console.WriteLine($"{affected} device(s) marked as Offline due to inactivity (> 30 minutes).");
        }

        // ---------------------------------------------------------
        // OPTIONAL EXTRA: TIMER-BASED SIMULATOR
        // ---------------------------------------------------------

        private static void HandleToggleTimerSimulator()
        {
            if (_simulatorTimer != null)
            {
                StopSimulator();
                Console.WriteLine("Timer reading simulator stopped.");
                return;
            }

            int deviceId = ReadPositiveInt("Device ID to simulate: ");
            int intervalSeconds = ReadPositiveInt("Interval in seconds (e.g., 10): ");

            _simulatorDeviceId = deviceId;
            _simulatorTimer = new System.Timers.Timer(intervalSeconds * 1000.0);
            _simulatorTimer.Elapsed += OnSimulatorTick;
            _simulatorTimer.AutoReset = true;
            _simulatorTimer.Start();

            Console.WriteLine($"Timer reading simulator started for Device {deviceId} every {intervalSeconds}s.");
        }

        private static void OnSimulatorTick(object? sender, ElapsedEventArgs e)
        {
            lock (_simulatorLock)
            {
                try
                {
                    using SmartBuildingServiceImpl bgService = new SmartBuildingServiceImpl();
                    List<Reading> generated = bgService.GenerateSampleReadings(_simulatorDeviceId, 1);
                    if (generated.Count > 0)
                    {
                        Reading r = generated[0];
                        Console.WriteLine($"\n[Simulator] Device {_simulatorDeviceId}: {r.ReadingValue} {r.Unit} (Reading #{r.ReadingId})");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n[Simulator Error] {ex.Message}");
                }
            }
        }

        private static void StopSimulator()
        {
            if (_simulatorTimer != null)
            {
                _simulatorTimer.Stop();
                _simulatorTimer.Dispose();
                _simulatorTimer = null;
            }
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





