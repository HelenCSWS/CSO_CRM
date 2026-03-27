using MySqlConnector;
using CSO_MVC.Models;

namespace CSO_MVC.DAL
{
    public class DAL_Reports
    {
        private readonly DBConnector _dbConnector = new DBConnector();

        public List<CSWSEstate> GetCSWSProductBrand()
        {
            var result = new List<CSWSEstate>();

            var sql = @"SELECT estate_name, estate_id FROM estates
WHERE billing_address_country = 'CSWS Products' AND deleted = 0";

            using var conn = _dbConnector.GetConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new CSWSEstate
                {
                    EstateId = reader.GetInt32("estate_id"),
                    EstateName = reader.GetString("estate_name")
                });
            }

            return result;
        }
    }
}
