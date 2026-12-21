
using System;
using System.IO;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace IoTSmartBuilding.Util
{
    public class PropertyReader
    {
        public static string GetConnectionString()
        {
            string filePath = Path.Combine(
                AppContext.BaseDirectory,
                "appsettings.json"
            );

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    "appsettings.json was not found.",
                    filePath
                );
            }

            string json = File.ReadAllText(filePath);

            using JsonDocument document = JsonDocument.Parse(json);

            JsonElement settings = document.RootElement
                .GetProperty("ConnectionStrings")
                .GetProperty("DefaultConnection");

            string hostname = settings.GetProperty("Hostname").GetString()!;
            string? databaseOverride = Environment.GetEnvironmentVariable("IOTSMARTBUILDING_DATABASE");
            string database = string.IsNullOrWhiteSpace(databaseOverride)
                ? settings.GetProperty("Database").GetString()!
                : databaseOverride;
            string username = settings.GetProperty("Username").GetString()!;
            string password = settings.GetProperty("Password").GetString()!;
            int port = settings.GetProperty("Port").GetInt32();

            bool integratedSecurity =
                settings.GetProperty("IntegratedSecurity").GetBoolean();

            bool trustServerCertificate =
                settings.GetProperty("TrustServerCertificate").GetBoolean();

            SqlConnectionStringBuilder builder =
                new SqlConnectionStringBuilder();

            builder.DataSource = $"{hostname},{port}";
            builder.InitialCatalog = database;
            builder.IntegratedSecurity = integratedSecurity;
            builder.TrustServerCertificate = trustServerCertificate;

            if (!integratedSecurity)
            {
                builder.UserID = username;
                builder.Password = password;
            }

            return builder.ConnectionString;
        }
    }
}
