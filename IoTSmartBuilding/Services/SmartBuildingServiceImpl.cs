using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Util;
using IoTSmartBuilding.Exceptions;
using IoTSmartBuilding.Dao;

namespace IoTSmartBuilding.Services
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

        public void Dispose()
        {
            if (_disposed)
                return;

            _dao.Dispose();
            _disposed = true;
        }

        public static decimal CalculateTariff(decimal totalKwh)
        {
            if (totalKwh <= 0m)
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

            return _dao.RegisterBuilding(building);
        }

        public int RegisterZone(Zone zone)
        {
            if (zone == null || string.IsNullOrWhiteSpace(zone.ZoneName))
            {
                throw new ValidationException("Zone name is required.");
            }

            try
            {
                return _dao.RegisterZone(zone);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new RecordNotFoundException("The specified building does not exist.");
            }
        }

        public int RegisterDevice(Device device)
        {
            if (device == null ||
                string.IsNullOrWhiteSpace(device.DeviceName) ||
                string.IsNullOrWhiteSpace(device.DeviceType) ||
                string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                throw new ValidationException("Device name, type and serial number are required.");
            }

            if (device.DeviceType != "Power" && device.DeviceType != "Temperature")
            {
                throw new ValidationException("Device type must be Power or Temperature.");
            }

            try
            {
                return _dao.RegisterDevice(device);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new RecordNotFoundException("The specified zone does not exist.");
            }
        }

        public int AddReading(Reading reading)
        {
            if (reading == null)
            {
                throw new InvalidReadingException("Reading object cannot be null.");
            }

            using SqlConnection conn = DbConnection.GetConnection();
            conn.Open();

            string deviceType;

            string devQuery = "SELECT DeviceType FROM Device WHERE DeviceId = @DeviceId;";
            using (SqlCommand cmd = new SqlCommand(devQuery, conn))
            {
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                using SqlDataReader reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    throw new RecordNotFoundException($"Device with ID {reading.DeviceId} not found.");
                }

                deviceType = reader.GetString(0);
            }

            if (deviceType.Equals("Temperature", StringComparison.OrdinalIgnoreCase))
            {
                if (!reading.Unit.Equals("Celsius", StringComparison.OrdinalIgnoreCase) ||
                    reading.ReadingValue < MIN_TEMPERATURE ||
                    reading.ReadingValue > MAX_TEMPERATURE)
                {
                    throw new InvalidReadingException("Temperature reading must be between -50 and 100 Celsius.");
                }
            }
            else if (deviceType.Equals("Power", StringComparison.OrdinalIgnoreCase))
            {
                if (!reading.Unit.Equals("kWh", StringComparison.OrdinalIgnoreCase) ||
                    reading.ReadingValue < MIN_POWER ||
                    reading.ReadingValue > MAX_POWER)
                {
                    throw new InvalidReadingException("Power reading must be between 0 and 100,000 kWh.");
                }
            }
            else
            {
                throw new InvalidReadingException("Unsupported device type.");
            }

            int readingId = _dao.AddReading(reading);

            var rules = new List<(int RuleId, decimal? Minimum, decimal? Maximum, string RuleName)>();
            string ruleQuery = @"
                SELECT r.RuleId, r.MinimumValue, r.MaximumValue, r.RuleName
                FROM ThresholdRule r
                INNER JOIN DeviceThresholdRule dtr ON r.RuleId = dtr.RuleId
                WHERE dtr.DeviceId = @DeviceId
                  AND r.MetricType = @MetricType
                  AND r.RuleStatus = 'Active';";

            using (SqlCommand ruleCmd = new SqlCommand(ruleQuery, conn))
            {
                ruleCmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                ruleCmd.Parameters.Add("@MetricType", SqlDbType.VarChar, 50).Value = deviceType;

                using SqlDataReader ruleReader = ruleCmd.ExecuteReader();
                while (ruleReader.Read())
                {
                    rules.Add((
                        ruleReader.GetInt32(0),
                        ruleReader.IsDBNull(1) ? null : ruleReader.GetDecimal(1),
                        ruleReader.IsDBNull(2) ? null : ruleReader.GetDecimal(2),
                        ruleReader.GetString(3)
                    ));
                }
            }

            foreach (var rule in rules)
            {
                bool breached =
                    (rule.Minimum.HasValue && reading.ReadingValue < rule.Minimum.Value) ||
                    (rule.Maximum.HasValue && reading.ReadingValue > rule.Maximum.Value);

                if (!breached)
                    continue;

                string checkDupQuery = @"
                    SELECT COUNT(1)
                    FROM Alert
                    WHERE DeviceId = @DeviceId
                      AND RuleId = @RuleId
                      AND CreatedAt >= DATEADD(MINUTE, -5, SYSDATETIME());";

                using (SqlCommand dupCmd = new SqlCommand(checkDupQuery, conn))
                {
                    dupCmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                    dupCmd.Parameters.Add("@RuleId", SqlDbType.Int).Value = rule.RuleId;
                    int count = Convert.ToInt32(dupCmd.ExecuteScalar());
                    if (count > 0)
                    {
                        continue;
                    }
                }

                string alertMsg = $"Threshold rule '{rule.RuleName}' breached by Device {reading.DeviceId}. Value: {reading.ReadingValue} {reading.Unit}";
                string insertAlert = @"
                    INSERT INTO Alert (DeviceId, ReadingId, RuleId, AlertMessage, Severity, AlertStatus)
                    VALUES (@DeviceId, @ReadingId, @RuleId, @AlertMessage, 'High', 'Open');";

                using (SqlCommand alertCmd = new SqlCommand(insertAlert, conn))
                {
                    alertCmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                    alertCmd.Parameters.Add("@ReadingId", SqlDbType.Int).Value = readingId;
                    alertCmd.Parameters.Add("@RuleId", SqlDbType.Int).Value = rule.RuleId;
                    alertCmd.Parameters.Add("@AlertMessage", SqlDbType.VarChar, 300).Value = alertMsg;
                    alertCmd.ExecuteNonQuery();
                }
            }

            return readingId;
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
            if (workOrder == null || string.IsNullOrWhiteSpace(workOrder.IssueDescription))
            {
                throw new ValidationException("Issue description is required for work order.");
            }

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
            using SqlConnection conn = DbConnection.GetConnection();
            conn.Open();

            string? status;
            using (SqlCommand cmd = new SqlCommand(
                "SELECT WorkOrderStatus FROM WorkOrder WHERE WorkOrderId = @WorkOrderId;", conn))
            {
                cmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                object? res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                {
                    throw new RecordNotFoundException($"Work order {workOrderId} not found.");
                }
                status = res.ToString();
            }

            if (!"Open".Equals(status, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException($"Work order {workOrderId} cannot be assigned because its status is '{status}'.");
            }

            string? techStatus;
            using (SqlCommand cmd = new SqlCommand(
                "SELECT TechnicianStatus FROM Technician WHERE TechnicianId = @TechnicianId;", conn))
            {
                cmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = technicianId;
                object? res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                {
                    throw new RecordNotFoundException($"Technician {technicianId} not found.");
                }
                techStatus = res.ToString();
            }

            if (!"Active".Equals(techStatus, StringComparison.OrdinalIgnoreCase))
            {
                throw new TechnicianUnavailableException($"Technician {technicianId} is not active/available (status: '{techStatus}').");
            }

            using (SqlCommand busyCmd = new SqlCommand(
                "SELECT COUNT(1) FROM WorkOrder WHERE TechnicianId = @TechnicianId AND WorkOrderStatus = 'Assigned';", conn))
            {
                busyCmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = technicianId;
                int activeCount = Convert.ToInt32(busyCmd.ExecuteScalar());
                if (activeCount > 0)
                {
                    throw new TechnicianUnavailableException($"Technician {technicianId} already has an assigned work order.");
                }
            }

            _dao.AssignWorkOrder(workOrderId, technicianId);
        }

        public void CloseWorkOrder(int workOrderId)
        {
            using SqlConnection conn = DbConnection.GetConnection();
            conn.Open();

            string? status;
            using (SqlCommand cmd = new SqlCommand(
                "SELECT WorkOrderStatus FROM WorkOrder WHERE WorkOrderId = @WorkOrderId;", conn))
            {
                cmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                object? res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                {
                    throw new RecordNotFoundException($"Work order {workOrderId} not found.");
                }
                status = res.ToString();
            }

            if (!"Assigned".Equals(status, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException($"Work order {workOrderId} cannot be closed because its status is '{status}'.");
            }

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
