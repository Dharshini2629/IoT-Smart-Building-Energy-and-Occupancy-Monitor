namespace IoTSmartBuilding.Exceptions
{
    public class DeviceOfflineException : SmartBuildingException
    {
        public DeviceOfflineException(string message)
            : base(message)
        {
        }
    }
}
