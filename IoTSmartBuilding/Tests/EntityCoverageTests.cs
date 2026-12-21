using NUnit.Framework;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;

namespace IoTSmartBuilding.Tests
{
    public class EntityCoverageTests
    {
        [Test]
        public void Entities_ConstructAndExposeProperties()
        {
            DateTime now = DateTime.Now;

            Exercise(new DeviceThresholdRule());
            Exercise(new DeviceThresholdRule(1, 2, now));
            Exercise(new EnergyConsumption());
            Exercise(new EnergyConsumption(1, 2, 12.5m, now));
            Exercise(new Occupancy());
            Exercise(new Occupancy(1, 2, 3, now));
            Exercise(new Sensor());
            Exercise(new Sensor(1, 2, "Occupancy", "Lobby", "Online", now));
            Exercise(new Technician());
            Exercise(new Technician(1, "Sam", "sam@example.com", "123", "Electrical", "Available"));
            Exercise(new Alert());
            Exercise(new Alert(1, 2, 3, 4, "Alert", "High", "Open", now));
            Exercise(new Building());
            Exercise(new Building(1, "HQ", "Main Road", "Chennai", now));
        }

        [Test]
        public void Exceptions_ConstructWithMessages()
        {
            Assert.That(new DeviceOfflineException("offline").Message, Is.EqualTo("offline"));
            Assert.That(new DuplicateAlertException("duplicate").Message, Is.EqualTo("duplicate"));
            Assert.That(new InvalidReadingException("invalid").Message, Is.EqualTo("invalid"));
            Assert.That(new RecordNotFoundException("missing").Message, Is.EqualTo("missing"));
            Assert.That(new SmartBuildingException("business").Message, Is.EqualTo("business"));
            Assert.That(new TechnicianUnavailableException("unavailable").Message, Is.EqualTo("unavailable"));
            Assert.That(new ValidationException("validation").Message, Is.EqualTo("validation"));
        }

        private static void Exercise(object instance)
        {
            foreach (var property in instance.GetType().GetProperties())
            {
                if (!property.CanRead || !property.CanWrite)
                    continue;

                object? value = property.GetValue(instance);
                property.SetValue(instance, value);
                _ = property.GetValue(instance);
            }
        }
    }
}
