using System.Data;
using Npgsql;

namespace BitAi.Insurance.Web.Data
{
    public class PostgresDb
    {
        private readonly string _connectionString;

        public PostgresDb(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing DefaultConnection connection string in configuration.");
        }

        public IDbConnection CreateConnection()
        {
            return new NpgsqlConnection(_connectionString);
        }
    }
}
