
using Microsoft.Data.SqlClient;

namespace IoTSmartBuilding.Util
{
    public class DbConnection
    {
        private static readonly string _connectionString =
            PropertyReader.GetConnectionString();

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}
