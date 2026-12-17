using System;

namespace IoTSmartBuilding.Exceptions
{
    public class SmartBuildingException : Exception
    {
        public SmartBuildingException(string message)
            : base(message)
        {
        }
    }
}
