using MySqlConnector;

namespace CSO_MVC.DAL
{
    public class DBConnector
    {
        private readonly string _connectionString = "Server=localhost;Port=3308;Database=csws_inventory;User Id=csaiuser;Password=toptop;SslMode=Preferred";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }
    }
}
