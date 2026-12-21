using System.Reflection;
using NUnit.Framework;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Main;
using IoTSmartBuilding.Services;

namespace IoTSmartBuilding.Tests
{
    [NonParallelizable]
    public class MainModuleCoverageTests
    {
        [Test]
        public void Run_ExercisesMenuAndHandlers()
        {
            TextReader originalIn = Console.In;
            TextWriter originalOut = Console.Out;

            try
            {
                Console.SetIn(new StringReader("\ninvalid\n0\n"));
                Console.SetOut(new StringWriter());
                MainModule.Run(Array.Empty<string>());

                ISmartBuildingService service = DispatchProxy.Create<ISmartBuildingService, ServiceProxy>();
                InvokeHandler("HandleRegisterBuilding", service, "Head Office\n1 Main Road\nChennai\n");
                InvokeHandler("HandleRegisterZone", service, "1\nLobby\n0\n");
                InvokeHandler("HandleRegisterDevice", service, "1\nMeter 1\nPower\nP-001\n\n");
                InvokeHandler("HandleAddReading", service, "1\n12.5\nkWh\n\n");
                InvokeHandler("HandleGenerateSampleReadings", service, "1\n2\n");
                InvokeHandler("HandleDefineThresholdRule", service, "Power limit\nPower\n\n\nkWh\n");
                InvokeHandler("HandleAssignRuleToDevice", service, "1\n1\n");
                InvokeHandler("HandleViewAlerts", service, "");
                InvokeHandler("HandleCreateWorkOrder", service, "1\nRepair meter\n");
                InvokeHandler("HandleAssignWorkOrder", service, "1\n1\n");
                InvokeHandler("HandleCloseWorkOrder", service, "1\n");
                InvokeHandler("HandleCalculateEnergyCost", service, "1\n2026-12-01\n2026-12-21\n");
                InvokeHandler("HandleEnergyPerZoneReport", service, "2026-12-21\n");
                InvokeHandler("HandleOfflineDevicesReport", service, "");
                InvokeHandler("HandleWorkOrdersByStatusReport", service, "");
                InvokeHandler("HandleMarkOfflineDevices", service, "");

                InvokeHandler("HandleRegisterBuilding", service, "\nHead Office\n\n1 Main Road\nChennai\n");
                InvokeHandler("HandleRegisterZone", service, "-1\n1\nLobby\n-1\n0\n");
                InvokeHandler("HandleAddReading", service, "0\n1\nbad\n12.5\nbad\nkWh\nbad\n2026-12-21 10:30\n");
                InvokeHandler("HandleDefineThresholdRule", service, "\nPower limit\nbad\nPower\nbad\n\nbad\n\nkWh\n");
            }
            finally
            {
                Console.SetIn(originalIn);
                Console.SetOut(originalOut);
            }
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

        public class ServiceProxy : DispatchProxy
        {
            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                switch (targetMethod?.Name)
                {
                    case "GenerateSampleReadings":
                        return new List<Reading>
                        {
                            new Reading(1, 1, 12.5m, "kWh", DateTime.Now)
                        };
                    case "GetAllAlerts":
                        return new List<Alert>
                        {
                            new Alert(1, 1, null, 1, "Threshold exceeded", "High", "Open", DateTime.Now)
                        };
                    case "GetEnergyPerZonePerDay":
                        return new List<EnergyPerZone>
                        {
                            new EnergyPerZone("Head Office", "Lobby", DateTime.Today, 12.5m)
                        };
                    case "GetOfflineDevices":
                        return new List<Device>
                        {
                            new Device(1, 1, "Meter 1", "Power", "P-001", "Offline", null)
                        };
                    case "GetWorkOrderStatusReport":
                        return new List<WorkOrderStatusReport>
                        {
                            new WorkOrderStatusReport("Open", 2)
                        };
                    case "CalculateEnergyConsumption":
                    case "CalculateEnergyCost":
                        return 12.5m;
                    case "RegisterBuilding":
                    case "RegisterZone":
                    case "RegisterDevice":
                    case "AddReading":
                    case "DefineThresholdRule":
                    case "CreateWorkOrder":
                    case "MarkOfflineDevices":
                        return 1;
                    default:
                        return null;
                }
            }
        }
    }
}
