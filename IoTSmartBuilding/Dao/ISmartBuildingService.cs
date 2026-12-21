using System;
using System.Collections.Generic;
using IoTSmartBuilding.Entities;

namespace IoTSmartBuilding.Dao
{
    public interface ISmartBuildingService
    {
        List<Building> GetBuildings();
        List<Zone> GetZones();
        List<Device> GetDevices();
        List<Technician> GetTechnicians();
        List<Technician> GetAvailableTechnicians();
        List<ThresholdRule> GetThresholdRules();
        List<ThresholdRule> GetAvailableThresholdRules(int deviceId);
        List<Reading> GetReadings();
        List<WorkOrder> GetAllWorkOrders();
        int GetPowerReadingCount(int zoneId, DateTime startDate, DateTime endDate);
        int RegisterBuilding(Building building);
        int RegisterZone(Zone zone);
        int RegisterDevice(Device device);
        int AddReading(Reading reading);
        List<Reading> GenerateSampleReadings(int deviceId, int numberOfReadings);
        int DefineThresholdRule(ThresholdRule rule);
        void AssignThresholdRuleToDevice(int deviceId, int ruleId);
        List<Alert> GetAllAlerts();
        int CreateWorkOrder(WorkOrder workOrder);
        void AssignWorkOrder(int workOrderId, int technicianId);
        void CloseWorkOrder(int workOrderId);
        decimal CalculateEnergyConsumption(int zoneId, DateTime startDate, DateTime endDate);
        decimal CalculateEnergyCost(int zoneId, DateTime startDate, DateTime endDate);
        int MarkOfflineDevices();
        List<EnergyPerZone> GetEnergyPerZonePerDay(DateTime date);
        List<Device> GetOfflineDevices();
        List<WorkOrder> GetWorkOrdersByStatus(string status);
        List<WorkOrderStatusReport> GetWorkOrderStatusReport();
    }
}
