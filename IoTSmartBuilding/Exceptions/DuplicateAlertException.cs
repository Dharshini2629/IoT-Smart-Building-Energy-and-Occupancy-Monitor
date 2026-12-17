namespace IoTSmartBuilding.Exceptions
{
    public class DuplicateAlertException : SmartBuildingException
    {
        public DuplicateAlertException(string message)
            : base(message)
        {
        }
    }
}
