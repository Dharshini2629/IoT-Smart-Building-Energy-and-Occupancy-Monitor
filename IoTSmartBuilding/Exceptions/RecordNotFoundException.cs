namespace IoTSmartBuilding.Exceptions
{
    public class RecordNotFoundException : SmartBuildingException
    {
        public RecordNotFoundException(string message)
            : base(message)
        {
        }
    }
}
