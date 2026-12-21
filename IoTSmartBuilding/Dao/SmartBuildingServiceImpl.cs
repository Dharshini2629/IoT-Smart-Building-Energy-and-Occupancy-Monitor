using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Util;
using IoTSmartBuilding.Exceptions;
using IoTSmartBuilding.Dao;

namespace IoTSmartBuilding.Dao
{
    public class SmartBuildingServiceImpl : ISmartBuildingService, IDisposable
    {
        private readonly SqlSmartBuildingDao _dao = new SqlSmartBuildingDao();
        private bool _disposed;

        private const decimal MIN_TEMPERATURE = -50m;
        private const decimal MAX_TEMPERATURE = 100m;
        private const decimal MIN_POWER = 0m;
        private const decimal MAX_POWER = 100000m;

        private const decimal FIRST_SLAB_LIMIT = 100m;
        private const decimal FIRST_SLAB_RATE = 5m;
        private const decimal SECOND_SLAB_RATE = 8m;

        public List<Building> GetBuildings() => _dao.GetBuildings();
        public List<Zone> GetZones() => _dao.GetZones();
        public List<Device> GetDevices() => _dao.GetDevices();
        public List<Technician> GetTechnicians() => _dao.GetTechnicians();
        public List<Technician> GetAvailableTechnicians() => _dao.GetAvailableTechnicians();
        public List<ThresholdRule> GetThresholdRules() => _dao.GetThresholdRules();
        public List<ThresholdRule> GetAvailableThresholdRules(int deviceId) => _dao.GetAvailableThresholdRules(deviceId);
        public List<Reading> GetReadings() => _dao.GetReadings();
        public List<WorkOrder> GetAllWorkOrders() => _dao.GetAllWorkOrders();

        public int GetPowerReadingCount(int zoneId, DateTime startDate, DateTime endDate)
        {
            if (startDate > endDate)
                throw new ValidationException("Start date cannot be after end date.");
            return _dao.GetPowerReadingCount(zoneId, startDate, endDate);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _dao.Dispose();
            _disposed = true;
        }

        public static decimal CalculateTariff(decimal totalKwh)
        {
            if (totalKwh < 0m)
                throw new ValidationException("Energy consumption cannot be negative.");
            if (totalKwh == 0m)
                return 0m;

            if (totalKwh <= FIRST_SLAB_LIMIT)
                return totalKwh * FIRST_SLAB_RATE;

            return (FIRST_SLAB_LIMIT * FIRST_SLAB_RATE) +
                   ((totalKwh - FIRST_SLAB_LIMIT) * SECOND_SLAB_RATE);
        }

        public int RegisterBuilding(Building building)
        {
            if (building == null ||
                string.IsNullOrWhiteSpace(building.BuildingName) ||
                string.IsNullOrWhiteSpace(building.Address))
            {
                throw new ValidationException("Building name and address are required.");
            }
            if (building.BuildingName.Length > 100 || building.Address.Length > 200 ||
                (building.City?.Length ?? 0) > 50)
            {
                throw new ValidationException("Building name, address, or city exceeds its maximum length.");
            }

            try
            {
                return _dao.RegisterBuilding(building);
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new ValidationException("A building with this name and address is already registered.");
            }
        }

        public int RegisterZone(Zone zone)
        {
            if (zone == null || zone.BuildingId <= 0 || string.IsNullOrWhiteSpace(zone.ZoneName))
            {
                throw new ValidationException("A valid building ID and zone name are required.");
            }
            if (zone.ZoneName.Length > 100 || (zone.FloorNumber.HasValue && zone.FloorNumber.Value < 0))
            {
                throw new ValidationException("Zone name must be at most 100 characters and floor number cannot be negative.");
            }

            try
            {
                return _dao.RegisterZone(zone);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new RecordNotFoundException("The specified building does not exist.");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new ValidationException("A zone with this name is already registered in the building.");
            }
        }

        public int RegisterDevice(Device device)
        {
            if (device == null || device.ZoneId <= 0 ||
                string.IsNullOrWhiteSpace(device.DeviceName) ||
                string.IsNullOrWhiteSpace(device.DeviceType) ||
                string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                throw new ValidationException("A valid zone ID, device name, type and serial number are required.");
            }
            if (device.DeviceName.Length > 100 || device.SerialNumber.Length > 100)
            {
                throw new ValidationException("Device name and serial number must be at most 100 characters.");
            }

            if (device.DeviceType != "Power" && device.DeviceType != "Temperature")
            {
                throw new ValidationException("Device type must be Power or Temperature.");
            }

            if (!string.IsNullOrWhiteSpace(device.DeviceStatus) &&
                !device.DeviceStatus.Equals("Online", StringComparison.OrdinalIgnoreCase) &&
                !device.DeviceStatus.Equals("Offline", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Device status must be Online or Offline.");
            }

            try
            {
                return _dao.RegisterDevice(device);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new RecordNotFoundException("The specified zone does not exist.");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new ValidationException("The device serial number is already registered.");
            }
        }

        public int AddReading(Reading reading)
        {
            if (reading == null || string.IsNullOrWhiteSpace(reading.Unit))
            {
                throw new InvalidReadingException("A reading and its unit are required.");
            }

            string deviceType;
            using (SqlConnection conn = DbConnection.GetConnection())
            {
                conn.Open();
                using SqlCommand cmd = new SqlCommand(
                    "SELECT DeviceType FROM Device WHERE DeviceId = @DeviceId;", conn);
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                object? result = cmd.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                {
                    throw new RecordNotFoundException($"Device with ID {reading.DeviceId} not found.");
                }
                deviceType = Convert.ToString(result)!;
            }

            if (deviceType.Equals("Temperature", StringComparison.OrdinalIgnoreCase))
            {
                if (!reading.Unit.Equals("Celsius", StringComparison.OrdinalIgnoreCase) ||
                    reading.ReadingValue < MIN_TEMPERATURE || reading.ReadingValue > MAX_TEMPERATURE)
                {
                    throw new InvalidReadingException("Temperature reading must be between -50 and 100 Celsius.");
                }
            }
            else if (deviceType.Equals("Power", StringComparison.OrdinalIgnoreCase))
            {
                if (!reading.Unit.Equals("kWh", StringComparison.OrdinalIgnoreCase) ||
                    reading.ReadingValue < MIN_POWER || reading.ReadingValue > MAX_POWER)
                {
                    throw new InvalidReadingException("Power reading must be between 0 and 100,000 kWh.");
                }
            }
            else
            {
                throw new InvalidReadingException("Unsupported device type.");
            }

            return _dao.AddReading(reading);
        }

        public List<Reading> GenerateSampleReadings(int deviceId, int numberOfReadings)
        {
            if (numberOfReadings <= 0 || numberOfReadings > 100)
            {
                throw new InvalidReadingException("Number of readings must be between 1 and 100.");
            }

            string deviceType;
            using (SqlConnection conn = DbConnection.GetConnection())
            {
                conn.Open();
                string query = "SELECT DeviceType FROM Device WHERE DeviceId = @DeviceId;";
                using SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = deviceId;
                object? res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                {
                    throw new RecordNotFoundException($"Device with ID {deviceId} not found.");
                }
                deviceType = res.ToString()!;
            }

            List<Reading> generated = new List<Reading>();
            Random rand = new Random();

            for (int i = 0; i < numberOfReadings; i++)
            {
                decimal val;
                string unit;
                if (deviceType.Equals("Temperature", StringComparison.OrdinalIgnoreCase))
                {
                    val = Math.Round((decimal)(rand.NextDouble() * 20.0 + 18.0), 2);
                    unit = "Celsius";
                }
                else if (deviceType.Equals("Power", StringComparison.OrdinalIgnoreCase))
                {
                    val = Math.Round((decimal)(rand.NextDouble() * 50.0 + 5.0), 2);
                    unit = "kWh";
                }
                else
                {
                    throw new InvalidReadingException("Unsupported device type.");
                }

                Reading reading = new Reading(0, deviceId, val, unit, DateTime.Now);
                int id = AddReading(reading);
                reading.ReadingId = id;
                generated.Add(reading);
            }

            return generated;
        }

        public int DefineThresholdRule(ThresholdRule rule)
        {
            if (rule == null ||
                string.IsNullOrWhiteSpace(rule.RuleName) ||
                string.IsNullOrWhiteSpace(rule.MetricType) ||
                string.IsNullOrWhiteSpace(rule.Unit))
            {
                throw new ValidationException("Rule name, metric type and unit are required.");
            }

            if (rule.MetricType != "Power" && rule.MetricType != "Temperature")
            {
                throw new ValidationException("Metric type must be Power or Temperature.");
            }

            if (rule.MetricType == "Temperature" && !rule.Unit.Equals("Celsius", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Temperature threshold rule must use unit Celsius.");
            }

            if (rule.MetricType == "Power" && !rule.Unit.Equals("kWh", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Power threshold rule must use unit kWh.");
            }

            if (!rule.MinimumValue.HasValue && !rule.MaximumValue.HasValue)
            {
                throw new ValidationException("At least one threshold value (minimum or maximum) is required.");
            }

            if (rule.MinimumValue.HasValue &&
                rule.MaximumValue.HasValue &&
                rule.MinimumValue.Value > rule.MaximumValue.Value)
            {
                throw new ValidationException("Minimum value cannot be greater than maximum value.");
            }

            return _dao.DefineThresholdRule(rule);
        }

        public void AssignThresholdRuleToDevice(int deviceId, int ruleId)
        {
            try
            {
                _dao.AssignThresholdRuleToDevice(deviceId, ruleId);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new RecordNotFoundException("Device or Threshold Rule not found.");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new ValidationException("Rule is already assigned to this device.");
            }
        }

        public List<Alert> GetAllAlerts()
        {
            return _dao.GetAllAlerts();
        }

        public int CreateWorkOrder(WorkOrder workOrder)
        {
            if (workOrder == null || workOrder.DeviceId <= 0 || string.IsNullOrWhiteSpace(workOrder.IssueDescription))
            {
                throw new ValidationException("A valid device ID and issue description are required for work order.");
            }
            if (workOrder.IssueDescription.Length > 300 || workOrder.TechnicianId.HasValue ||
                (!string.IsNullOrWhiteSpace(workOrder.WorkOrderStatus) &&
                 !workOrder.WorkOrderStatus.Equals("Open", StringComparison.OrdinalIgnoreCase)))
            {
                throw new ValidationException("New work orders must be Open, unassigned, and have an issue description of at most 300 characters.");
            }
            workOrder.WorkOrderStatus = "Open";

            try
            {
                return _dao.CreateWorkOrder(workOrder);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new RecordNotFoundException("Device not found.");
            }
        }

        public void AssignWorkOrder(int workOrderId, int technicianId)
        {
            try
            {
                _dao.AssignWorkOrder(workOrderId, technicianId);
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                throw new TechnicianUnavailableException($"Technician {technicianId} already has an assigned work order.");
            }
        }

        public void CloseWorkOrder(int workOrderId)
        {
            _dao.CloseWorkOrder(workOrderId);
        }

        public decimal CalculateEnergyConsumption(int zoneId, DateTime startDate, DateTime endDate)
        {
            if (startDate > endDate)
            {
                throw new ValidationException("Start date cannot be after end date.");
            }

            using (SqlConnection conn = DbConnection.GetConnection())
            {
                conn.Open();
                using SqlCommand cmd = new SqlCommand("SELECT COUNT(1) FROM Zone WHERE ZoneId = @ZoneId;", conn);
                cmd.Parameters.Add("@ZoneId", SqlDbType.Int).Value = zoneId;
                int count = Convert.ToInt32(cmd.ExecuteScalar());
                if (count == 0)
                {
                    throw new RecordNotFoundException($"Zone {zoneId} not found.");
                }
            }

            return _dao.CalculateEnergyConsumption(zoneId, startDate, endDate);
        }

        public decimal CalculateEnergyCost(int zoneId, DateTime startDate, DateTime endDate)
        {
            return CalculateTariff(CalculateEnergyConsumption(zoneId, startDate, endDate));
        }

        public int MarkOfflineDevices()
        {
            return _dao.MarkOfflineDevices();
        }

        public List<EnergyPerZone> GetEnergyPerZonePerDay(DateTime date)
        {
            return _dao.GetEnergyPerZonePerDay(date);
        }

        public List<Device> GetOfflineDevices()
        {
            return _dao.GetOfflineDevices();
        }

        public List<WorkOrderStatusReport> GetWorkOrderStatusReport()
        {
            return _dao.GetWorkOrderStatusReport();
        }

        public List<WorkOrder> GetWorkOrdersByStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status) ||
                (!status.Equals("Open", StringComparison.OrdinalIgnoreCase) &&
                 !status.Equals("Assigned", StringComparison.OrdinalIgnoreCase) &&
                 !status.Equals("Closed", StringComparison.OrdinalIgnoreCase)))
            {
                throw new ValidationException("Invalid work order status filter. Use Open, Assigned or Closed.");
            }

            return _dao.GetWorkOrdersByStatus(status);
        }
    }
}
