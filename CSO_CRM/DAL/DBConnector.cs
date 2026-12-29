using MySqlConnector;
using System.Data;

namespace CSO_CRM.DAL
{
    public class DBConnector
    {
        private readonly string _connectionString = "Server=localhost;Port=3308;Database=csws_inventory;User Id=csaiuser;Password=toptop;SslMode=Preferred";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        public string getConnectionString()
        {
            return _connectionString;
        }
        public void Exe_SQL(bool isStoredProc, string command, Dictionary<string, string> sql_command_parameters = null)
        {
            // CSWSMySQLConnection DBConnections = new CSWSMySQLConnection();

            using (MySqlConnection mysqlConnection = new MySqlConnection(_connectionString))
            {
                using (MySqlCommand mysqlCmd = new MySqlCommand(command, mysqlConnection))
                {

                    if (isStoredProc) // if store procedure
                        mysqlCmd.CommandType = CommandType.StoredProcedure;

                    // if query has parameters
                    if (sql_command_parameters != null)
                    {
                        foreach (var pair in sql_command_parameters)
                        {
                            mysqlCmd.Parameters.AddWithValue(pair.Key, pair.Value);
                        }
                    }

                    // db executive
                    try
                    {
                        mysqlConnection.Open();
                        mysqlCmd.ExecuteNonQuery();

                    }
                    catch (System.Exception ex)
                    {
                        Console.WriteLine(ex.Message);
                        throw;
                    }
                }
            }
        }

        public bool Execute_SQ(     bool isStoredProc,    string command,    Dictionary<string, string> sql_command_parameters = null)
        {
            try
            {
                using (MySqlConnection mysqlConnection = new MySqlConnection(_connectionString))
                using (MySqlCommand mysqlCmd = new MySqlCommand(command, mysqlConnection))
                {
                    // Stored Procedure
                    if (isStoredProc)
                    {
                        mysqlCmd.CommandType = CommandType.StoredProcedure;
                    }

                    // Parameters
                    if (sql_command_parameters != null)
                    {
                        foreach (var pair in sql_command_parameters)
                        {
                            mysqlCmd.Parameters.AddWithValue(pair.Key, pair.Value ?? string.Empty);
                        }
                    }

                    // Execute SQL
                    mysqlConnection.Open();

                    int affectedRows = mysqlCmd.ExecuteNonQuery();

                    return affectedRows >= 0;
                }
            }
            catch (Exception ex)
            {
                // Replace with your logger if available
                Console.WriteLine($"Database Error: {ex.Message}");

                return false;
            }
        }
        public object ExecuteScalar(bool isStoredProc, string command, Dictionary<string, string> sql_command_parameters = null)
        {
            using (MySqlConnection mysqlConnection = new MySqlConnection(_connectionString))
            {
                using (MySqlCommand mysqlCmd = new MySqlCommand(command, mysqlConnection))
                {
                    if (isStoredProc)
                        mysqlCmd.CommandType = CommandType.StoredProcedure;

                    if (sql_command_parameters != null)
                    {
                        foreach (var pair in sql_command_parameters)
                        {
                            mysqlCmd.Parameters.AddWithValue(pair.Key, pair.Value);
                        }
                    }

                    try
                    {
                        mysqlConnection.Open();
                        return mysqlCmd.ExecuteScalar();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex.Message);
                        throw;
                    }
                }
            }
        }

        public DataTable GetDataFromDatabase(bool isStoredProc, string command, Dictionary<string, string> sql_command_parameters = null)
        {
            //  CSWSMySQLConnection DBConnections = new CSWSMySQLConnection();

            //using (MySqlConnection mysqlConnection = DBConnections.MySqlConnection()) // why the hell I can use this? 

            using (MySqlConnection mysqlConnection = new MySqlConnection(_connectionString))
            {
                //  string test = mysqlConnection.State.ToString();

                using (MySqlCommand mysqlCmd = new MySqlCommand(command, mysqlConnection))
                {
                    if (isStoredProc) // if store procedure
                        mysqlCmd.CommandType = CommandType.StoredProcedure;

                    // if query has parameters
                    if (sql_command_parameters != null)
                    {
                        foreach (var pair in sql_command_parameters)
                        {
                            mysqlCmd.Parameters.AddWithValue(pair.Key, pair.Value);
                        }
                    }

                    // db executive
                    try
                    {
                        mysqlConnection.Open();
                        MySqlDataReader myReader = mysqlCmd.ExecuteReader();
                        DataTable dataTable = new DataTable();
                        dataTable.Load(myReader);
                        return dataTable;

                    }
                    catch (System.Exception ex)
                    {
                        Console.WriteLine(ex.Message);
                        throw;
                    }

                }
            }
        }

    }
}
