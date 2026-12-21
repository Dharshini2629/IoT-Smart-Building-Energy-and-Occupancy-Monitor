using System;
using System.Collections.Generic;
using System.Reflection;
using IoTSmartBuilding.Dao;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Main;
using NUnit.Framework;

namespace IoTSmartBuilding.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class MainModuleCoverageTests
    {
        [Test]
        public void Run_ExercisesMenuHandlers()
        {
            ISmartBuildingService service = DispatchProxy.Create<ISmartBuildingService, MainServiceProxy>();
            string input = string.Join(Environment.NewLine, new[]
            {
                "1", "Test Building", "Test Address", "",
                "2", "M", "1", "Test Zone", "",
                "3", "99", "1", "Test Device", "Power", "SN-1", "",
                "4", "M", "1", "10", "",
                "5", "1", "2",
                "6", "Test Rule", "Power", "", "", "kWh",
                "7", "1", "99", "1",
                "8",
                "9", "1", "Test issue",
                "10", "99", "1", "1",
                "11", "99", "1",
                "12", "99", "1", "2026-12-01", "2026-12-02",
                "13", "2026-12-02",
                "14",
                "15",
                "16", "Open",
                "17",
                "19",
                "0"
            }) + Environment.NewLine;

            TextReader originalIn = Console.In;
            TextWriter originalOut = Console.Out;
            try
            {
                Console.SetIn(new System.IO.StringReader(input));
                Console.SetOut(new System.IO.StringWriter());
                MainModule.Run(Array.Empty<string>(), service);
            }
            finally
            {
                Console.SetIn(originalIn);
                Console.SetOut(originalOut);
            }
        }
    }

    public class MainServiceProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "GetBuildings":
                    return new List<Building> { new Building(1, "Building", "Address", "City", null) };
                case "GetZones":
                    return new List<Zone> { new Zone(1, 1, "Zone", 1, null) };
                case "GetDevices":
                    return new List<Device> { new Device(1, 1, "Device", "Power", "SN-1", "Online", null) };
                case "GetTechnicians":
                case "GetAvailableTechnicians":
                    return new List<Technician> { new Technician(1, "Technician", "test@test.local", null, "Electrical", "Active") };
                case "GetThresholdRules":
                case "GetAvailableThresholdRules":
                    return new List<ThresholdRule> { new ThresholdRule(1, "Rule", "Power", null, 100m, "kWh", "Active") };
                case "GetReadings":
                    return new List<Reading> { new Reading(1, 1, 10m, "kWh", DateTime.Today) };
                case "GetAllWorkOrders":
                case "GetWorkOrdersByStatus":
                    return new List<WorkOrder> { new WorkOrder(1, 1, null, "Issue", "Open", DateTime.Today, null) };
                case "GetAllAlerts":
                    return new List<Alert> { new Alert(1, 1, 1, 1, "Alert", "High", "Open", DateTime.Today) };
                case "GenerateSampleReadings":
                    return new List<Reading> { new Reading(1, 1, 10m, "kWh", DateTime.Today) };
                case "GetPowerReadingCount":
                    return 1;
                case "RegisterBuilding":
                case "RegisterZone":
                case "RegisterDevice":
                case "AddReading":
                case "DefineThresholdRule":
                case "CreateWorkOrder":
                    return 1;
                case "CalculateEnergyConsumption":
                case "CalculateEnergyCost":
                    return 10m;
                case "MarkOfflineDevices":
                    return 1;
                case "GetEnergyPerZonePerDay":
                    return new List<EnergyPerZone> { new EnergyPerZone("Building", "Zone", DateTime.Today, 10m) };
                case "GetOfflineDevices":
                    return new List<Device> { new Device(1, 1, "Device", "Power", "SN-1", "Offline", null) };
                case "GetWorkOrderStatusReport":
                    return new List<WorkOrderStatusReport> { new WorkOrderStatusReport("Open", 1) };
                default:
                    return null;
            }
        }
    }
}
