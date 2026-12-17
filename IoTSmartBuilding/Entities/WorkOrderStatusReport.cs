namespace IoTSmartBuilding.Entities
{
    public class WorkOrderStatusReport
    {
        public string Status { get; set; }
        public int TotalCount { get; set; }

        public WorkOrderStatusReport()
        {
            Status = string.Empty;
        }

        public WorkOrderStatusReport(string status, int totalCount)
        {
            Status = status;
            TotalCount = totalCount;
        }
    }
}
