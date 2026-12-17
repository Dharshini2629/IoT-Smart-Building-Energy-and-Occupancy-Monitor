
using System;

namespace IoTSmartBuilding.Entities
{
    public class WorkOrder
    {
        private int workOrderId;
        private int deviceId;
        private int? technicianId;
        private string issueDescription;
        private string? workOrderStatus;
        private DateTime? createdAt;
        private DateTime? closedAt;

        public WorkOrder()
        {
            workOrderId = 0;
            deviceId = 0;
            technicianId = null;
            issueDescription = string.Empty;
            workOrderStatus = null;
            createdAt = null;
            closedAt = null;
        }

        public WorkOrder(int workOrderId, int deviceId,
            int? technicianId, string issueDescription,
            string? workOrderStatus, DateTime? createdAt,
            DateTime? closedAt)
        {
            this.workOrderId = workOrderId;
            this.deviceId = deviceId;
            this.technicianId = technicianId;
            this.issueDescription = issueDescription;
            this.workOrderStatus = workOrderStatus;
            this.createdAt = createdAt;
            this.closedAt = closedAt;
        }

        public int WorkOrderId
        {
            get { return workOrderId; }
            set { workOrderId = value; }
        }

        public int DeviceId
        {
            get { return deviceId; }
            set { deviceId = value; }
        }

        public int? TechnicianId
        {
            get { return technicianId; }
            set { technicianId = value; }
        }

        public string IssueDescription
        {
            get { return issueDescription; }
            set { issueDescription = value; }
        }

        public string? WorkOrderStatus
        {
            get { return workOrderStatus; }
            set { workOrderStatus = value; }
        }

        public DateTime? CreatedAt
        {
            get { return createdAt; }
            set { createdAt = value; }
        }

        public DateTime? ClosedAt
        {
            get { return closedAt; }
            set { closedAt = value; }
        }
    }
}
