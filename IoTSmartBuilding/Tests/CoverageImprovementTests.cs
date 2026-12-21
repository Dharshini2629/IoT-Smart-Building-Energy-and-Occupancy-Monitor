using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;
using IoTSmartBuilding.Main;
using IoTSmartBuilding.Services;

namespace IoTSmartBuilding.Tests
{
    [NonParallelizable]
    public class CoverageImprovementTests
    {
        [Test]
        public void ConsoleHelpers_ValidAndInvalidInputs_ReturnExpectedValues()
        {
            Assert.That(InvokeHelper("ReadRequiredString", "\nName\n"), Is.EqualTo("Name"));
            Assert.That(InvokeHelper("ReadOptionalString", "\n"), Is.Null);
            Assert.That(InvokeHelper("ReadOptionalString", "Lobby\n"), Is.EqualTo("Lobby"));
            Assert.That(InvokeHelper("ReadPositiveInt", "bad\n0\n5\n"), Is.EqualTo(5));
            Assert.That(InvokeHelper("ReadOptionalNonNegativeInt", "\n"), Is.Null);
            Assert.That(InvokeHelper("ReadOptionalNonNegativeInt", "-1\n2\n"), Is.EqualTo(2));
            Assert.That(InvokeHelper("ReadDecimal", "bad\n12.5\n"), Is.EqualTo(12.5m));
            Assert.That(InvokeHelper("ReadOptionalDecimal", "\n"), Is.Null);
            Assert.That(InvokeHelper("ReadOptionalDecimal", "bad\n7.25\n"), Is.EqualTo(7.25m));
            Assert.That(InvokeHelper("ReadDate", "bad\n2026-12-21\n"), Is.EqualTo(new DateTime(2026, 12, 21)));
            Assert.That(InvokeHelper("ReadOptionalDate", "\n"), Is.Null);
            Assert.That(InvokeHelper("ReadOptionalDate", "bad\n2026-12-21\n"), Is.EqualTo(new DateTime(2026, 12, 21)));
            Assert.That(InvokeHelper("ReadOptionalDateTime", "\n"), Is.Null);
            Assert.That(InvokeHelper("ReadOptionalDateTime", "bad\n2026-12-21 10:30\n"), Is.InstanceOf<DateTime>());
            Assert.That(InvokeHelper("ReadChoice", "bad\nPower\n", "Power", "Temperature"), Is.EqualTo("Power"));
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(100)]
        [TestCase(100.01)]
        [TestCase(250)]
        public void Tariff_AllSlabPaths_ReturnExpected(decimal kwh)
        {
            decimal expected = kwh switch
            {
                <= 0 => 0m,
                <= 100 => kwh * 5m,
                _ => 500m + ((kwh - 100m) * 8m)
            };

            Assert.That(SmartBuildingServiceImpl.CalculateTariff(kwh), Is.EqualTo(expected));
        }

        [TestCaseSource(nameof(InvalidBuildings))]
        public void RegisterBuilding_InvalidStates_ThrowsValidation(Building? building)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<ValidationException>(() => service.RegisterBuilding(building!));
        }

        [TestCaseSource(nameof(InvalidZones))]
        public void RegisterZone_InvalidStates_ThrowsValidation(Zone? zone)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<ValidationException>(() => service.RegisterZone(zone!));
        }

        [TestCaseSource(nameof(InvalidDevices))]
        public void RegisterDevice_InvalidStates_ThrowsValidation(Device? device)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<ValidationException>(() => service.RegisterDevice(device!));
        }

        [TestCaseSource(nameof(InvalidRules))]
        public void DefineThresholdRule_InvalidStates_ThrowsValidation(ThresholdRule? rule)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<ValidationException>(() => service.DefineThresholdRule(rule!));
        }

        [TestCaseSource(nameof(InvalidWorkOrders))]
        public void CreateWorkOrder_InvalidStates_ThrowsValidation(WorkOrder? workOrder)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<ValidationException>(() => service.CreateWorkOrder(workOrder!));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(101)]
        public void GenerateSampleReadings_InvalidCount_ThrowsInvalidReading(int count)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<InvalidReadingException>(() => service.GenerateSampleReadings(1, count));
        }

        [TestCase("", "")]
        [TestCase("Pending", "Pending")]
        [TestCase("Cancelled", "Cancelled")]
        public void GetWorkOrdersByStatus_InvalidFilter_ThrowsValidation(string status, string ignored)
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<ValidationException>(() => service.GetWorkOrdersByStatus(status));
        }

        [Test]
        public void Service_DisposeTwice_IsSafe()
        {
            SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            service.Dispose();
            Assert.DoesNotThrow(service.Dispose);
        }

        [Test]
        public void AddReading_NullObject_ThrowsInvalidReading()
        {
            using SmartBuildingServiceImpl service = new SmartBuildingServiceImpl();
            Assert.Throws<InvalidReadingException>(() => service.AddReading(null!));
        }

        [Test]
        [NonParallelizable]
        public void Run_AllMenuChoices_CoversSwitchAndExceptionBranches()
        {
            TextReader originalIn = Console.In;
            TextWriter originalOut = Console.Out;

            string input = string.Join("", new[]
            {
                "1\nCoverage Building\nCoverage Address\nCoverage City\n",
                "2\n1\nCoverage Zone\n1\n",
                "3\n1\nCoverage Device\nPower\nCOV-SN-1\n2026-12-21\n",
                "4\n1\n25\nCelsius\n\n",
                "5\n1\n1\n",
                "6\nCoverage Rule\nTemperature\n10\n20\nCelsius\n",
                "7\n1\n1\n",
                "8\n",
                "9\n1\nCoverage issue\n",
                "10\n1\n1\n",
                "11\n1\n",
                "12\n1\n2026-12-01\n2026-12-21\n",
                "13\n2026-12-21\n",
                "14\n",
                "15\n",
                "16\n",
                "17\n1\n1\n",
                "17\n",
                "invalid\n",
                "0\n"
            });

            try
            {
                Console.SetIn(new StringReader(input));
                Console.SetOut(new StringWriter());
                Assert.DoesNotThrow(() => MainModule.Run(Array.Empty<string>()));
            }
            finally
            {
                Console.SetIn(originalIn);
                Console.SetOut(originalOut);
            }
        }

        [Test]
        [NonParallelizable]
        public void MainHandlers_PopulatedAndEmptyResults_CoverReportBranches()
        {
            ISmartBuildingService populated = DispatchProxy.Create<ISmartBuildingService, CoverageServiceProxy>();
            InvokeHandler("HandleRegisterBuilding", populated, "Head Office\nMain Road\nChennai\n");
            InvokeHandler("HandleRegisterZone", populated, "1\nLobby\n2\n");
            InvokeHandler("HandleRegisterDevice", populated, "1\nMeter\nPower\nM-001\n2026-12-21\n");
            InvokeHandler("HandleAddReading", populated, "1\n12.5\nkWh\n2026-12-21 10:30\n");
            InvokeHandler("HandleGenerateSampleReadings", populated, "1\n2\n");
            InvokeHandler("HandleDefineThresholdRule", populated, "Power Rule\nPower\n10\n20\nkWh\n");
            InvokeHandler("HandleAssignRuleToDevice", populated, "1\n1\n");
            InvokeHandler("HandleViewAlerts", populated, "");
            InvokeHandler("HandleCreateWorkOrder", populated, "1\nRepair meter\n");
            InvokeHandler("HandleAssignWorkOrder", populated, "1\n1\n");
            InvokeHandler("HandleCloseWorkOrder", populated, "1\n");
            InvokeHandler("HandleCalculateEnergyCost", populated, "1\n2026-12-01\n2026-12-21\n");
            InvokeHandler("HandleEnergyPerZoneReport", populated, "2026-12-21\n");
            InvokeHandler("HandleOfflineDevicesReport", populated, "");
            InvokeHandler("HandleWorkOrdersByStatusReport", populated, "");
            InvokeHandler("HandleMarkOfflineDevices", populated, "");

            ISmartBuildingService empty = DispatchProxy.Create<ISmartBuildingService, EmptyCoverageServiceProxy>();
            InvokeHandler("HandleViewAlerts", empty, "");
            InvokeHandler("HandleEnergyPerZoneReport", empty, "2026-12-21\n");
            InvokeHandler("HandleOfflineDevicesReport", empty, "");
            InvokeHandler("HandleWorkOrdersByStatusReport", empty, "");
        }

        private static IEnumerable<TestCaseData> InvalidBuildings()
        {
            yield return new TestCaseData((Building?)null);
            yield return new TestCaseData(new Building(0, "", "Address", "City", null));
            yield return new TestCaseData(new Building(0, "Building", "", "City", null));
        }

        private static IEnumerable<TestCaseData> InvalidZones()
        {
            yield return new TestCaseData((Zone?)null);
            yield return new TestCaseData(new Zone(0, 1, "", 1, null));
        }

        private static IEnumerable<TestCaseData> InvalidDevices()
        {
            yield return new TestCaseData((Device?)null);
            yield return new TestCaseData(new Device(0, 1, "", "Power", "SN-1", null, null));
            yield return new TestCaseData(new Device(0, 1, "Meter", "Humidity", "SN-2", null, null));
        }

        private static IEnumerable<TestCaseData> InvalidRules()
        {
            yield return new TestCaseData((ThresholdRule?)null);
            yield return new TestCaseData(new ThresholdRule(0, "", "Power", null, null, "kWh", "Active"));
            yield return new TestCaseData(new ThresholdRule(0, "Rule", "Humidity", 1m, 2m, "Percent", "Active"));
            yield return new TestCaseData(new ThresholdRule(0, "Rule", "Temperature", 10m, 20m, "kWh", "Active"));
            yield return new TestCaseData(new ThresholdRule(0, "Rule", "Power", 10m, 20m, "Celsius", "Active"));
            yield return new TestCaseData(new ThresholdRule(0, "Rule", "Power", null, null, "kWh", "Active"));
            yield return new TestCaseData(new ThresholdRule(0, "Rule", "Power", 30m, 20m, "kWh", "Active"));
        }

        private static IEnumerable<TestCaseData> InvalidWorkOrders()
        {
            yield return new TestCaseData((WorkOrder?)null);
            yield return new TestCaseData(new WorkOrder(0, 1, null, "", null, null, null));
        }

        private static void InvokeHandler(string methodName, ISmartBuildingService service, string input)
        {
            TextReader originalIn = Console.In;
            TextWriter originalOut = Console.Out;

            try
            {
                Console.SetIn(new StringReader(input));
                Console.SetOut(new StringWriter());
                MethodInfo method = typeof(MainModule).GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic)!;
                method.Invoke(null, new object[] { service });
            }
            finally
            {
                Console.SetIn(originalIn);
                Console.SetOut(originalOut);
            }
        }

        public class CoverageServiceProxy : DispatchProxy
        {
            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                switch (targetMethod?.Name)
                {
                    case "GenerateSampleReadings":
                        return new List<Reading> { new Reading(1, 1, 12.5m, "kWh", DateTime.Now) };
                    case "GetAllAlerts":
                        return new List<Alert> { new Alert(1, 1, null, 1, "Threshold exceeded", "High", "Open", DateTime.Now) };
                    case "GetEnergyPerZonePerDay":
                        return new List<EnergyPerZone> { new EnergyPerZone("HQ", "Lobby", DateTime.Today, 150m) };
                    case "GetOfflineDevices":
                        return new List<Device> { new Device(1, 1, "Meter", "Power", "M-001", "Offline", null) };
                    case "GetWorkOrderStatusReport":
                        return new List<WorkOrderStatusReport> { new WorkOrderStatusReport("Open", 2) };
                    case "CalculateEnergyConsumption":
                    case "CalculateEnergyCost":
                        return 150m;
                    default:
                        return 1;
                }
            }
        }

        public class EmptyCoverageServiceProxy : DispatchProxy
        {
            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                switch (targetMethod?.Name)
                {
                    case "GetAllAlerts":
                        return new List<Alert>();
                    case "GetEnergyPerZonePerDay":
                        return new List<EnergyPerZone>();
                    case "GetOfflineDevices":
                        return new List<Device>();
                    case "GetWorkOrderStatusReport":
                        return new List<WorkOrderStatusReport>();
                    default:
                        return 1;
                }
            }
        }

        private static object? InvokeHelper(string methodName, string input, params object[] arguments)
        {
            TextReader originalIn = Console.In;
            TextWriter originalOut = Console.Out;

            try
            {
                Console.SetIn(new StringReader(input));
                Console.SetOut(new StringWriter());

                MethodInfo method = typeof(MainModule).GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic)!;
                object?[] invokeArgs;

                if (methodName == "ReadChoice")
                    invokeArgs = new object[] { "Prompt: ", arguments.Cast<string>().ToArray() };
                else
                    invokeArgs = new object[] { "Prompt: " };

                return method.Invoke(null, invokeArgs);
            }
            finally
            {
                Console.SetIn(originalIn);
                Console.SetOut(originalOut);
            }
        }
    }
}
