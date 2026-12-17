namespace IoTSmartBuilding.Exceptions
{
    public class ValidationException : SmartBuildingException
    {
        public ValidationException(string message)
            : base(message)
        {
        }
    }
}
