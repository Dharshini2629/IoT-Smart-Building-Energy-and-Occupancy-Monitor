using System;
using System.Collections.Generic;
using IoTSmartBuilding.Entities;

namespace IoTSmartBuilding.Dao
{
    public interface ISmartBuildingDao
    {
        int RegisterBuilding(Building building);
        int RegisterZone(Zone zone);
        int RegisterDevice(Device device);
        int AddReading(Reading reading);
        int DefineThresholdRule(ThresholdRule rule);
        void AssignThresholdRuleToDevice(int deviceId, int ruleId);
        List<Alert> GetAllAlerts();
        int CreateWorkOrder(WorkOrder workOrder);
        void AssignWorkOrder(int workOrderId, int technicianId);
        void CloseWorkOrder(int workOrderId);
        decimal CalculateEnergyConsumption(int zoneId, DateTime startDate, DateTime endDate);
        int MarkOfflineDevices();
        List<EnergyPerZone> GetEnergyPerZonePerDay(DateTime date);
        List<Device> GetOfflineDevices();
        List<WorkOrder> GetWorkOrdersByStatus(string status);
        List<WorkOrderStatusReport> GetWorkOrderStatusReport();
    }
}
