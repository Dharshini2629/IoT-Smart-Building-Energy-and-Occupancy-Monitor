using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using NUnit.Framework;
using IoTSmartBuilding.Dao;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;
using IoTSmartBuilding.Main;
using IoTSmartBuilding.Util;

namespace IoTSmartBuilding.Tests
{
    [SetUpFixture]
    public class TestDatabaseEnvironment
    {
        [OneTimeSetUp]
        public void ConfigureTestDatabase()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("IOTSMARTBUILDING_DATABASE")))
            {
                Environment.SetEnvironmentVariable(
                    "IOTSMARTBUILDING_DATABASE",
                    "IoTSmartBuildingDB_Test",
                    EnvironmentVariableTarget.Process);
            }
        }
    }

    public class SmartBuildingTests
    {
        // =========================================================
        // TC05 / TC08: PURE UNIT TESTS (VALIDATION & TARIFF LOGIC)
        // =========================================================

        [Test]
        public void CalculateTariff_WithinFirstSlab_UsesFivePerKwh()
        {
            decimal cost = SmartBuildingServiceImpl.CalculateTariff(80m);
            Assert.That(cost, Is.EqualTo(400m));
        }

        [Test]
        public void CalculateTariff_AtSlabBoundary_UsesFivePerKwh()
        {
            decimal cost = SmartBuildingServiceImpl.CalculateTariff(100m);
            Assert.That(cost, Is.EqualTo(500m));
        }

        [Test]
        public void CalculateTariff_AboveFirstSlab_UsesTwoSlabRates()
        {
            // 100 * 5 + 50 * 8 = 500 + 400 = 900
            decimal cost = SmartBuildingServiceImpl.CalculateTariff(150m);
            Assert.That(cost, Is.EqualTo(900m));
        }

        [TestCase(0, 0)]
        [TestCase(0.01, 0.05)]
        [TestCase(99.99, 499.95)]
        [TestCase(100, 500)]
        [TestCase(100.01, 500.08)]
        [TestCase(150, 900)]
        public void CalculateTariff_BoundaryAndRepresentativeValues_ReturnsExpected(decimal kwh, decimal expectedCost)
        {
            Assert.That(SmartBuildingServiceImpl.CalculateTariff(kwh), Is.EqualTo(expectedCost));
        }

        [Test]
        public void CalculateTariff_NegativeConsumption_ThrowsValidationException()
        {
            Assert.Throws<ValidationException>(() => SmartBuildingServiceImpl.CalculateTariff(-1m));
        }

        [Test]
        public void RegisterBuilding_EmptyName_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Building building = new Building(0, "   ", "123 Street", "Chennai", null);

            Assert.Throws<ValidationException>(() => service.RegisterBuilding(building));
        }

        [Test]
        public void RegisterZone_EmptyName_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Zone zone = new Zone(0, 1, "", 1, null);

            Assert.Throws<ValidationException>(() => service.RegisterZone(zone));
        }

        [Test]
        public void RegisterDevice_InvalidDeviceType_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Device device = new Device(0, 1, "Sensor X", "Humidity", "HUM-001", null, null);

            Assert.Throws<ValidationException>(() => service.RegisterDevice(device));
        }

        [Test]
        public void AddReading_NullReading_ThrowsInvalidReadingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            Assert.Throws<InvalidReadingException>(() => service.AddReading(null!));
        }

        [Test]
        public void DefineThresholdRule_MismatchedUnit_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            ThresholdRule rule = new ThresholdRule(0, "Bad Temp Rule", "Temperature", 10m, 30m, "kWh", "Active");

            Assert.Throws<ValidationException>(() => service.DefineThresholdRule(rule));
        }

        [Test]
        public void DefineThresholdRule_MinGreaterThanMax_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            ThresholdRule rule = new ThresholdRule(0, "Invalid Range", "Temperature", 40m, 20m, "Celsius", "Active");

            Assert.Throws<ValidationException>(() => service.DefineThresholdRule(rule));
        }

        [Test]
        public void CreateWorkOrder_EmptyDescription_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            WorkOrder workOrder = new WorkOrder(0, 1, null, "  ", null, null, null);

            Assert.Throws<ValidationException>(() => service.CreateWorkOrder(workOrder));
        }

        [Test]
        public void CalculateEnergyCost_StartAfterEnd_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            Assert.Throws<ValidationException>(() =>
                service.CalculateEnergyCost(1, new DateTime(2026, 12, 10), new DateTime(2026, 12, 5)));
        }

        [Test]
        public void GetWorkOrdersByStatus_InvalidStatus_ThrowsSmartBuildingException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            Assert.Throws<ValidationException>(() => service.GetWorkOrdersByStatus("Pending"));
        }

        // =========================================================
        // DATABASE-BACKED TESTS (FR1-FR5, BR1-BR4, R1-R3, EXCEPTIONS)
        // Each test creates isolated rows and cleans them up in finally.
        // =========================================================

        [Test]
        public void BR1_AddReading_ValidTemperature_AllowsInsert()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");

            int readingId = service.AddReading(new Reading(0, deviceId, 24.5m, "Celsius", DateTime.Now));
            scope.TrackReading(readingId);

            Assert.That(readingId, Is.GreaterThan(0));
        }

        [Test]
        public void BR1_AddReading_OutOfRangeTemperature_ThrowsInvalidReadingException()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");

            // Demo Scenario A1: reading of 900 degrees is rejected
            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, deviceId, 900m, "Celsius", DateTime.Now)));
        }

        [Test]
        public void BR1_AddReading_PowerUnitOnTemperatureDevice_IsRejected()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");

            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, deviceId, 25m, "kWh", DateTime.Now)));
        }

        [Test]
        public void BR1_AddReading_NegativePower_ThrowsInvalidReadingException()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Power");

            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, deviceId, -5m, "kWh", DateTime.Now)));
        }

        [Test]
        public void BR1_AddReading_PhysicalRangeBoundaries_AcceptsLimitsAndRejectsOutside()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int temperatureDeviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int powerDeviceId = scope.CreateDevice(service, zoneId, "Power");

            foreach (decimal value in new[] { -50m, 100m })
            {
                int readingId = service.AddReading(new Reading(0, temperatureDeviceId, value, "Celsius", DateTime.Now));
                scope.TrackReading(readingId);
            }

            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, temperatureDeviceId, -50.01m, "Celsius", DateTime.Now)));
            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, temperatureDeviceId, 100.01m, "Celsius", DateTime.Now)));

            foreach (decimal value in new[] { 0m, 100000m })
            {
                int readingId = service.AddReading(new Reading(0, powerDeviceId, value, "kWh", DateTime.Now));
                scope.TrackReading(readingId);
            }

            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, powerDeviceId, -0.01m, "kWh", DateTime.Now)));
            Assert.Throws<InvalidReadingException>(() =>
                service.AddReading(new Reading(0, powerDeviceId, 100000.01m, "kWh", DateTime.Now)));
        }

        [Test]
        public void BR2_MarkOfflineDevices_SilentDeviceMarkedOffline_ActiveDeviceStaysOnline()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int activeDeviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int silentDeviceId = scope.CreateDevice(service, zoneId, "Temperature");

            int recentReadingId = service.AddReading(
                new Reading(0, activeDeviceId, 22m, "Celsius", DateTime.Now));
            scope.TrackReading(recentReadingId);

            int oldReadingId = service.AddReading(
                new Reading(0, silentDeviceId, 22m, "Celsius", DateTime.Now.AddMinutes(-45)));
            scope.TrackReading(oldReadingId);

            List<Device> offline = service.GetOfflineDevices();
            Assert.That(offline.Any(device => device.DeviceId == activeDeviceId), Is.False);
            Assert.That(offline.Any(device => device.DeviceId == silentDeviceId), Is.True);
        }

        [Test]
        public void BR3_AddReading_ThreeBreachesWithinTwoMinutes_RaisesSingleAlert()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int ruleId = scope.CreateRule(service, "Temperature", 18m, 28m, "Celsius");
            service.AssignThresholdRuleToDevice(deviceId, ruleId);
            scope.TrackDeviceRule(deviceId, ruleId);

            // Demo Scenario A1: three high readings within two minutes produce a single alert
            scope.TrackReading(service.AddReading(new Reading(0, deviceId, 35m, "Celsius", DateTime.Now)));
            scope.TrackReading(service.AddReading(new Reading(0, deviceId, 36m, "Celsius", DateTime.Now)));
            scope.TrackReading(service.AddReading(new Reading(0, deviceId, 37m, "Celsius", DateTime.Now)));

            List<Alert> deviceAlerts = service.GetAllAlerts().FindAll(a => a.DeviceId == deviceId && a.RuleId == ruleId);
            foreach (Alert alert in deviceAlerts)
            {
                scope.TrackAlert(alert.AlertId);
            }

            Assert.That(deviceAlerts, Has.Count.EqualTo(1));
        }

        [Test]
        public void BR3_ConcurrentBreaches_CreateOnlyOneAlert()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int ruleId = scope.CreateRule(service, "Temperature", 18m, 28m, "Celsius");
            service.AssignThresholdRuleToDevice(deviceId, ruleId);
            scope.TrackDeviceRule(deviceId, ruleId);

            Task<int>[] inserts = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
            {
                using SmartBuildingServiceImpl concurrentService = new SmartBuildingServiceImpl();
                return concurrentService.AddReading(new Reading(0, deviceId, 35m, "Celsius", DateTime.Now));
            })).ToArray();
            int[] readingIds = Task.WhenAll(inserts).GetAwaiter().GetResult();
            foreach (int readingId in readingIds)
                scope.TrackReading(readingId);

            List<Alert> alerts = service.GetAllAlerts().FindAll(alert => alert.DeviceId == deviceId && alert.RuleId == ruleId);
            foreach (Alert alert in alerts)
                scope.TrackAlert(alert.AlertId);
            Assert.That(alerts, Has.Count.EqualTo(1));
        }

        [Test]
        public void BR3_ReadingsBelowMinimumAndAboveMaximum_CreateAlertsForTheCorrectRules()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int belowDeviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int aboveDeviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int belowRuleId = scope.CreateRule(service, "Temperature", 40m, 70m, "Celsius");
            int aboveRuleId = scope.CreateRule(service, "Temperature", 40m, 70m, "Celsius");
            service.AssignThresholdRuleToDevice(belowDeviceId, belowRuleId);
            service.AssignThresholdRuleToDevice(aboveDeviceId, aboveRuleId);
            scope.TrackDeviceRule(belowDeviceId, belowRuleId);
            scope.TrackDeviceRule(aboveDeviceId, aboveRuleId);

            int belowReadingId = service.AddReading(new Reading(0, belowDeviceId, 39m, "Celsius", DateTime.Now));
            int aboveReadingId = service.AddReading(new Reading(0, aboveDeviceId, 71m, "Celsius", DateTime.Now));
            scope.TrackReading(belowReadingId);
            scope.TrackReading(aboveReadingId);

            List<Alert> alerts = service.GetAllAlerts()
                .FindAll(alert => alert.DeviceId == belowDeviceId || alert.DeviceId == aboveDeviceId);
            foreach (Alert alert in alerts)
                scope.TrackAlert(alert.AlertId);

            Assert.That(alerts, Has.Count.EqualTo(2));
            Assert.That(alerts.Any(alert => alert.DeviceId == belowDeviceId && alert.RuleId == belowRuleId && alert.ReadingId == belowReadingId), Is.True);
            Assert.That(alerts.Any(alert => alert.DeviceId == aboveDeviceId && alert.RuleId == aboveRuleId && alert.ReadingId == aboveReadingId), Is.True);
            Assert.That(alerts, Has.All.Property(nameof(Alert.Severity)).EqualTo("High"));
        }

        [Test]
        public void BR3_AddReading_WithinThreshold_RaisesNoAlert()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");
            int ruleId = scope.CreateRule(service, "Temperature", 18m, 28m, "Celsius");
            service.AssignThresholdRuleToDevice(deviceId, ruleId);
            scope.TrackDeviceRule(deviceId, ruleId);

            scope.TrackReading(service.AddReading(new Reading(0, deviceId, 24m, "Celsius", DateTime.Now)));

            List<Alert> deviceAlerts = service.GetAllAlerts().FindAll(a => a.DeviceId == deviceId && a.RuleId == ruleId);
            Assert.That(deviceAlerts, Is.Empty);
        }

        [Test]
        public void BR4_And_CoreLogic_WorkOrderLifecycle_And_TechnicianAvailability()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Power");
            int activeTechId = scope.CreateTechnician("Active");
            int inactiveTechId = scope.CreateTechnician("Inactive");

            int workOrder1 = scope.CreateWorkOrder(service, deviceId, "Check meter 1");
            int workOrder2 = scope.CreateWorkOrder(service, deviceId, "Check meter 2");

            // Initial Open state appears in R3 report
            List<WorkOrder> openOrders = service.GetWorkOrdersByStatus("Open");
            Assert.That(openOrders.Any(order => order.WorkOrderId == workOrder1), Is.True);

            // Missing technician on valid Open work order -> RecordNotFoundException
            Assert.Throws<RecordNotFoundException>(() =>
                service.AssignWorkOrder(workOrder1, -999));

            // Inactive technician rejected
            Assert.Throws<TechnicianUnavailableException>(() =>
                service.AssignWorkOrder(workOrder1, inactiveTechId));

            // Only active and currently available technicians are offered for assignment.
            Assert.That(service.GetAvailableTechnicians().Any(technician => technician.TechnicianId == activeTechId), Is.True);
            Assert.That(service.GetAvailableTechnicians().Any(technician => technician.TechnicianId == inactiveTechId), Is.False);

            // Available technician accepted -> status becomes Assigned
            service.AssignWorkOrder(workOrder1, activeTechId);
            Assert.That(service.GetAvailableTechnicians().Any(technician => technician.TechnicianId == activeTechId), Is.False);

            List<WorkOrder> assignedOrders = service.GetWorkOrdersByStatus("Assigned");
            Assert.That(assignedOrders.Any(order => order.WorkOrderId == workOrder1 && order.TechnicianId == activeTechId), Is.True);
            Assert.That(assignedOrders.Single(order => order.WorkOrderId == workOrder1).TechnicianName, Is.Not.Null.And.Not.Empty);
            List<WorkOrderStatusReport> groupedReport = service.GetWorkOrderStatusReport();
            Assert.That(groupedReport.Any(row => row.Status == "Assigned" && row.TotalCount >= 1), Is.True);

            // Same technician now busy -> rejected for workOrder2
            Assert.Throws<TechnicianUnavailableException>(() =>
                service.AssignWorkOrder(workOrder2, activeTechId));

            // Assigning an already Assigned work order -> SmartBuildingException
            int secondTechId = scope.CreateTechnician("Active");
            Assert.Throws<ValidationException>(() =>
                service.AssignWorkOrder(workOrder1, secondTechId));

            // Close workOrder1 -> status becomes Closed, technician becomes available again
            service.CloseWorkOrder(workOrder1);
            Assert.That(service.GetAvailableTechnicians().Any(technician => technician.TechnicianId == activeTechId), Is.True);
            List<WorkOrder> closed = service.GetWorkOrdersByStatus("Closed");
            Assert.That(closed.Any(order => order.WorkOrderId == workOrder1 && order.ClosedAt.HasValue), Is.True);

            service.AssignWorkOrder(workOrder2, activeTechId);
            service.CloseWorkOrder(workOrder2);
        }

        [Test]
        public void BR4_ConcurrentAssignments_AllocateTechnicianToOnlyOneOrder()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Power");
            int technicianId = scope.CreateTechnician("Active");
            int firstOrderId = scope.CreateWorkOrder(service, deviceId, "Concurrent work order A");
            int secondOrderId = scope.CreateWorkOrder(service, deviceId, "Concurrent work order B");

            Task<bool>[] assignments = new[] { firstOrderId, secondOrderId }.Select(orderId => Task.Run(() =>
            {
                using SmartBuildingServiceImpl concurrentService = new SmartBuildingServiceImpl();
                try
                {
                    concurrentService.AssignWorkOrder(orderId, technicianId);
                    return true;
                }
                catch (TechnicianUnavailableException)
                {
                    return false;
                }
            })).ToArray();

            bool[] results = Task.WhenAll(assignments).GetAwaiter().GetResult();
            Assert.That(results.Count(result => result), Is.EqualTo(1));
            Assert.That(results.Count(result => !result), Is.EqualTo(1));
        }

        [Test]
        public void FR1_Registration_RejectsDuplicateDeviceSerial()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            string serialNumber = $"DUP-{Guid.NewGuid():N}";

            int deviceId = service.RegisterDevice(new Device(0, zoneId, "Power Meter", "Power", serialNumber, null, null));
            scope.TrackDevice(deviceId);
            Assert.Throws<ValidationException>(() =>
                service.RegisterDevice(new Device(0, zoneId, "Second Meter", "Power", serialNumber, null, null)));
        }

        [Test]
        public void FR5_And_Reports_EnergyCostAndReportsReturnExpectedResults()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            DateTime testDay = new DateTime(2099, 1, 15);
            DateTime secondDay = new DateTime(2099, 1, 16);
            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int powerDeviceId = scope.CreateDevice(service, zoneId, "Power");
            Assert.That(service.GetPowerReadingCount(zoneId, testDay, testDay), Is.EqualTo(0));

            scope.TrackReading(service.AddReading(new Reading(0, powerDeviceId, 80m, "kWh", testDay.AddHours(9))));
            scope.TrackReading(service.AddReading(new Reading(0, powerDeviceId, 70m, "kWh", testDay.AddHours(10))));
            scope.TrackReading(service.AddReading(new Reading(0, powerDeviceId, 80m, "kWh", secondDay.AddHours(9))));

            Assert.That(service.GetPowerReadingCount(zoneId, testDay, testDay), Is.EqualTo(2));

            // Set 1: Total = 150 kWh -> 100*5 + 50*8 = 900
            decimal consumption = service.CalculateEnergyConsumption(zoneId, testDay, testDay);
            decimal costAboveSlab = service.CalculateEnergyCost(zoneId, testDay, testDay);
            Assert.That(consumption, Is.EqualTo(150m));
            Assert.That(costAboveSlab, Is.EqualTo(900m));

            // Set 2: Total = 80 kWh -> 80*5 = 400
            decimal costWithinSlab = service.CalculateEnergyCost(zoneId, secondDay, secondDay);
            Assert.That(costWithinSlab, Is.EqualTo(400m));

            // R1: Energy per zone per day
            List<EnergyPerZone> energyReport = service.GetEnergyPerZonePerDay(testDay);
            Assert.That(energyReport.Any(row => row.TotalEnergy == 150m), Is.True);
        }

        [Test]
        public void GetRecordListings_ReturnInsertedRowsWithRelatedNames()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Power");
            int technicianId = scope.CreateTechnician("Active");
            int ruleId = scope.CreateRule(service, "Power", null, 100m, "kWh");
            int readingId = service.AddReading(new Reading(0, deviceId, 25m, "kWh", DateTime.Now));
            scope.TrackReading(readingId);
            int workOrderId = scope.CreateWorkOrder(service, deviceId, "Listing work order");

            Assert.That(service.GetBuildings().Any(item => item.BuildingId == buildingId), Is.True);
            Assert.That(service.GetZones().Single(item => item.ZoneId == zoneId).BuildingName, Does.StartWith("TestBld_"));
            Device listedDevice = service.GetDevices().Single(item => item.DeviceId == deviceId);
            Assert.That(listedDevice.ZoneName, Does.StartWith("TestZone_"));
            Assert.That(listedDevice.DeviceType, Is.EqualTo("Power"));
            Assert.That(service.GetTechnicians().Any(item => item.TechnicianId == technicianId), Is.True);
            Assert.That(service.GetThresholdRules().Any(item => item.RuleId == ruleId), Is.True);
            Assert.That(service.GetAvailableThresholdRules(deviceId).Any(item => item.RuleId == ruleId), Is.True);
            service.AssignThresholdRuleToDevice(deviceId, ruleId);
            scope.TrackDeviceRule(deviceId, ruleId);
            Assert.That(service.GetAvailableThresholdRules(deviceId).Any(item => item.RuleId == ruleId), Is.False);
            Assert.That(service.GetReadings().Single(item => item.ReadingId == readingId).DeviceName, Is.EqualTo(listedDevice.DeviceName));
            WorkOrder listedOrder = service.GetAllWorkOrders().Single(item => item.WorkOrderId == workOrderId);
            Assert.That(listedOrder.DeviceName, Is.EqualTo(listedDevice.DeviceName));
        }

        [Test]
        public async Task ReadingSimulator_SavesRepeatedReadingsAndStopsOnCancellation()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Power");
            int ruleId = scope.CreateRule(service, "Power", 100m, null, "kWh");
            service.AssignThresholdRuleToDevice(deviceId, ruleId);
            scope.TrackDeviceRule(deviceId, ruleId);
            List<Reading> generated = new List<Reading>();
            List<Exception> errors = new List<Exception>();

            using ReadingSimulator simulator = new ReadingSimulator(() => new SmartBuildingServiceImpl(), deviceId, 1);
            simulator.Start(reading => generated.Add(reading), error => errors.Add(error));
            Assert.Throws<InvalidOperationException>(() =>
                simulator.Start(reading => generated.Add(reading), error => errors.Add(error)));

            DateTime deadline = DateTime.UtcNow.AddSeconds(15);
            while (simulator.SavedReadingCount < 2 && DateTime.UtcNow < deadline)
                await Task.Delay(100);

            await simulator.StopAsync();
            foreach (Reading reading in generated)
                scope.TrackReading(reading.ReadingId);

            Assert.That(errors, Is.Empty);
            Assert.That(simulator.SavedReadingCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(generated, Has.All.Property(nameof(Reading.DeviceId)).EqualTo(deviceId));
            Assert.That(generated, Has.All.Property(nameof(Reading.Unit)).EqualTo("kWh"));
            Assert.That(generated, Has.All.Property(nameof(Reading.ReadingId)).GreaterThan(0));
            Assert.That(service.GetReadings().Count(reading => generated.Any(saved => saved.ReadingId == reading.ReadingId)),
                Is.EqualTo(generated.Count));
            List<Alert> simulatorAlerts = service.GetAllAlerts()
                .FindAll(alert => alert.DeviceId == deviceId && alert.RuleId == ruleId);
            foreach (Alert alert in simulatorAlerts)
                scope.TrackAlert(alert.AlertId);
            Assert.That(simulatorAlerts, Has.Count.EqualTo(1));
            Assert.That(generated.Any(reading => simulatorAlerts[0].ReadingId == reading.ReadingId), Is.True);

            int savedCountWhenStopped = simulator.SavedReadingCount;
            await Task.Delay(1100);
            Assert.That(simulator.SavedReadingCount, Is.EqualTo(savedCountWhenStopped));
        }

        [Test]
        public void RecordNotFound_NonExistentIds_ThrowsRecordNotFoundException()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            Assert.Throws<RecordNotFoundException>(() =>
                service.AddReading(new Reading(0, -999, 25m, "Celsius", DateTime.Now)));

            Assert.Throws<RecordNotFoundException>(() =>
                service.AssignWorkOrder(-999, 1));

            Assert.Throws<RecordNotFoundException>(() =>
                service.CloseWorkOrder(-999));

            Assert.Throws<RecordNotFoundException>(() =>
                service.CalculateEnergyCost(-999, DateTime.Today, DateTime.Today));
        }

        [Test]
        public void BR2_AddReading_ToOfflineDevice_RestoresOnlineStatus()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Temperature");

            service.MarkOfflineDevices();
            Assert.That(service.GetOfflineDevices().Any(device => device.DeviceId == deviceId), Is.True);

            int readingId = service.AddReading(new Reading(0, deviceId, 23m, "Celsius", DateTime.Now));
            scope.TrackReading(readingId);

            Assert.That(service.GetOfflineDevices().Any(device => device.DeviceId == deviceId), Is.False);
        }

        [Test]
        public void FR2_GenerateSampleReadings_ValidDevice_InsertsRequestedCount()
        {
            using TestFixtureScope scope = new TestFixtureScope();
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();

            int buildingId = scope.CreateBuilding(service);
            int zoneId = scope.CreateZone(service, buildingId);
            int deviceId = scope.CreateDevice(service, zoneId, "Power");

            List<Reading> readings = service.GenerateSampleReadings(deviceId, 3);
            foreach (Reading r in readings)
            {
                scope.TrackReading(r.ReadingId);
            }

            Assert.That(readings, Has.Count.EqualTo(3));
            Assert.That(readings, Has.All.Matches<Reading>(reading => reading.Unit == "kWh"));
        }

        // =========================================================
        // ISOLATED TEST FIXTURE HELPER WITH CLEANUP
        // =========================================================

        private sealed class TestFixtureScope : IDisposable
        {
            public TestFixtureScope()
            {
                if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("IOTSMARTBUILDING_DATABASE")))
                {
                    throw new InvalidOperationException(
                        "Set IOTSMARTBUILDING_DATABASE to a disposable SQL Server test database before running database-backed tests.");
                }
            }

            private readonly string _token = Guid.NewGuid().ToString("N")[..8];
            private readonly List<int> _alertIds = new List<int>();
            private readonly List<int> _readingIds = new List<int>();
            private readonly List<(int DeviceId, int RuleId)> _deviceRules = new List<(int, int)>();
            private readonly List<int> _workOrderIds = new List<int>();
            private readonly List<int> _ruleIds = new List<int>();
            private readonly List<int> _deviceIds = new List<int>();
            private readonly List<int> _zoneIds = new List<int>();
            private readonly List<int> _buildingIds = new List<int>();
            private readonly List<int> _technicianIds = new List<int>();

            public int CreateBuilding(SmartBuildingServiceImpl service)
            {
                int id = service.RegisterBuilding(new Building(0, $"TestBld_{_token}", "Test Addr", "TestCity", null));
                _buildingIds.Add(id);
                return id;
            }

            public int CreateZone(SmartBuildingServiceImpl service, int buildingId)
            {
                int id = service.RegisterZone(new Zone(0, buildingId, $"TestZone_{_token}_{_zoneIds.Count}", 1, null));
                _zoneIds.Add(id);
                return id;
            }

            public int CreateDevice(SmartBuildingServiceImpl service, int zoneId, string deviceType)
            {
                int id = service.RegisterDevice(
                    new Device(0, zoneId, $"TestDev_{_token}_{_deviceIds.Count}", deviceType, $"SN_{_token}_{_deviceIds.Count}", null, DateTime.Today));
                _deviceIds.Add(id);
                return id;
            }

            public int CreateRule(SmartBuildingServiceImpl service, string metricType, decimal? min, decimal? max, string unit)
            {
                int id = service.DefineThresholdRule(
                    new ThresholdRule(0, $"TestRule_{_token}_{_ruleIds.Count}", metricType, min, max, unit, "Active"));
                _ruleIds.Add(id);
                return id;
            }

            public int CreateWorkOrder(SmartBuildingServiceImpl service, int deviceId, string desc)
            {
                int id = service.CreateWorkOrder(new WorkOrder(0, deviceId, null, desc, null, null, null));
                _workOrderIds.Add(id);
                return id;
            }

            public int CreateTechnician(string status)
            {
                using SqlConnection conn = DbConnection.GetConnection();
                conn.Open();
                using SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO Technician (TechnicianName, Email, Phone, Specialization, TechnicianStatus)
                    VALUES (@Name, @Email, '9999999999', 'Testing', @Status);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", conn);
                cmd.Parameters.Add("@Name", SqlDbType.VarChar, 100).Value = $"TestTech_{_token}_{_technicianIds.Count}";
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = $"tech_{_token}_{_technicianIds.Count}@test.local";
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
                int id = Convert.ToInt32(cmd.ExecuteScalar());
                _technicianIds.Add(id);
                return id;
            }

            public void TrackReading(int id) => _readingIds.Add(id);
            public void TrackAlert(int id) => _alertIds.Add(id);
            public void TrackDevice(int id) => _deviceIds.Add(id);
            public void TrackDeviceRule(int deviceId, int ruleId) => _deviceRules.Add((deviceId, ruleId));

            public void Dispose()
            {
                using SqlConnection conn = DbConnection.GetConnection();
                conn.Open();

                foreach (int id in _alertIds)
                    ExecuteDelete(conn, "DELETE FROM Alert WHERE AlertId = @Id", id);

                foreach (int id in _readingIds)
                {
                    ExecuteDelete(conn, "DELETE FROM Alert WHERE ReadingId = @Id", id);
                    ExecuteDelete(conn, "DELETE FROM Reading WHERE ReadingId = @Id", id);
                }

                foreach (var pair in _deviceRules)
                {
                    using SqlCommand cmd = new SqlCommand(
                        "DELETE FROM DeviceThresholdRule WHERE DeviceId = @DeviceId AND RuleId = @RuleId", conn);
                    cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = pair.DeviceId;
                    cmd.Parameters.Add("@RuleId", SqlDbType.Int).Value = pair.RuleId;
                    cmd.ExecuteNonQuery();
                }

                foreach (int id in _workOrderIds)
                    ExecuteDelete(conn, "DELETE FROM WorkOrder WHERE WorkOrderId = @Id", id);

                foreach (int id in _ruleIds)
                    ExecuteDelete(conn, "DELETE FROM ThresholdRule WHERE RuleId = @Id", id);

                foreach (int id in _deviceIds)
                    ExecuteDelete(conn, "DELETE FROM Device WHERE DeviceId = @Id", id);

                foreach (int id in _zoneIds)
                    ExecuteDelete(conn, "DELETE FROM Zone WHERE ZoneId = @Id", id);

                foreach (int id in _buildingIds)
                    ExecuteDelete(conn, "DELETE FROM Building WHERE BuildingId = @Id", id);

                foreach (int id in _technicianIds)
                    ExecuteDelete(conn, "DELETE FROM Technician WHERE TechnicianId = @Id", id);
            }

            private static void ExecuteDelete(SqlConnection conn, string sql, int id)
            {
                using SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                cmd.ExecuteNonQuery();
            }
        }
    }
}

