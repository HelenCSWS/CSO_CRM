namespace CSO_CRM.DAL
{
    public sealed class DAL_Helpers(DBConnector db)
    {
        public List<ProvinceOption> getProvincesByUser(int province_id)
        {
            const string sql = """
                SELECT short_name, province_id
                FROM lkup_provinces
                WHERE province_id <> 0
                  AND UPPER(TRIM(short_name)) <> 'ALL'
                  AND (@provinceId = 0 OR province_id = @provinceId)
                ORDER BY province_id
                """;

            var provinces = new List<ProvinceOption>();
            using var connection = db.GetConnection();
            connection.Open();
            using var command = new MySqlConnector.MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@provinceId", province_id);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                provinces.Add(new ProvinceOption(
                    reader.GetInt32("province_id"),
                    reader.GetString("short_name")));
            }

            return provinces;
        }

        public List<StoreTypeOption> getStoreType(int province_id)
        {
            const string sql = """
                SELECT lkup_store_type_id, license_name
                FROM lkup_store_types
                WHERE province_id = @provinceId
                ORDER BY license_name
                """;

            var storeTypes = new List<StoreTypeOption>();
            using var connection = db.GetConnection();
            connection.Open();
            using var command = new MySqlConnector.MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@provinceId", province_id);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                storeTypes.Add(new StoreTypeOption(
                    reader.GetInt32("lkup_store_type_id"),
                    reader.GetString("license_name")));
            }

            return storeTypes;
        }

        public List<SCUserOption> getSCUsersByProvince(int province_id)
        {
            const string sql = """
                SELECT CONCAT_WS(' ', first_name, last_name) AS fullname, user_id
                FROM users
                WHERE province_id = @provinceId
                  AND deleted = 0
                  AND lkup_user_type_id = 1
                ORDER BY first_name, last_name
                """;

            var users = new List<SCUserOption>();
            using var connection = db.GetConnection();
            connection.Open();
            using var command = new MySqlConnector.MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@provinceId", province_id);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                users.Add(new SCUserOption(
                    reader.GetInt32("user_id"),
                    reader.GetString("fullname")));
            }

            return users;
        }

        public List<int> getSalesYear(int province_id)
        {
            const string sql = """
                SELECT DISTINCT YEAR(sale_date) AS sale_year
                FROM ssds_sales
                WHERE province_id = @provinceId
                  AND YEAR(sale_date) > 0
                ORDER BY sale_year DESC
                """;

            var years = new List<int>();
            using var connection = db.GetConnection();
            connection.Open();
            using var command = new MySqlConnector.MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@provinceId", province_id);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                years.Add(Convert.ToInt32(reader["sale_year"]));
            }

            return years;
        }

        public List<int> getSalesMonth(int year, int province_id)
        {
            const string sql = """
                SELECT DISTINCT MONTH(sale_date) AS sale_month
                FROM ssds_sales
                WHERE province_id = @provinceId
                  AND YEAR(sale_date) = @year
                  AND MONTH(sale_date) > 0
                ORDER BY sale_month DESC
                """;

            var months = new List<int>();
            using var connection = db.GetConnection();
            connection.Open();
            using var command = new MySqlConnector.MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@provinceId", province_id);
            command.Parameters.AddWithValue("@year", year);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                months.Add(Convert.ToInt32(reader["sale_month"]));
            }

            return months;
        }
    }

    public sealed record ProvinceOption(int ProvinceId, string ShortName);
    public sealed record StoreTypeOption(int StoreTypeId, string LicenseName);
    public sealed record SCUserOption(int UserId, string FullName);
}
