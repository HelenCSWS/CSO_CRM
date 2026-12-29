namespace CSO_MVC.DAL
{
    public sealed class DAL_Search(DBConnector db)
    {
        public async Task<IReadOnlyList<ProductSearchSuggestion>> SearchProductSuggestions(
            int productType, int provinceId, string term, bool startsWith,
            CancellationToken cancellationToken = default)
        {
            if (productType is not (1 or 2))
                throw new ArgumentOutOfRangeException(nameof(productType));

            term = (term ?? string.Empty).Trim();
            if (term.Length < 3) return [];
            term = term[..Math.Min(term.Length, 100)];
            var escapedTerm = term.Replace("!", "!!").Replace("%", "!%")
                .Replace("_", "!_");
            var searchPattern = (startsWith ? string.Empty : "%") + escapedTerm + "%";
            var searchByCode = term.All(character => character is >= '0' and <= '9');
            var wineSearchColumn = searchByCode ? "wi.cspc_code" : "w.wine_name";
            var beerSearchColumn = searchByCode ? "bi.cspc_code" : "b.beer_name";

            var sql = productType == 1 ? $"""
                SELECT w.wine_id AS product_id, w.wine_name AS product_name,
                       w.vintage, wc.display_name, wi.cspc_code
                FROM wines w
                JOIN wines_info wi ON wi.wine_id = w.wine_id
                JOIN lkup_wine_color_types wc
                  ON wc.lkup_wine_color_type_id = w.lkup_wine_color_type_id
                WHERE wi.province_id = @provinceId
                  AND w.deleted = 0 AND wi.deleted = 0
                  AND {wineSearchColumn} LIKE @searchPattern ESCAPE '!'
                ORDER BY w.wine_name, w.vintage DESC, wi.cspc_code
                LIMIT 20
                """ : $"""
                SELECT b.beer_id AS product_id, b.beer_name AS product_name,
                       bi.cspc_code
                FROM beers b
                JOIN beers_info bi ON bi.beer_id = b.beer_id
                WHERE bi.province_id = @provinceId
                  AND b.deleted = 0 AND bi.deleted = 0
                  AND {beerSearchColumn} LIKE @searchPattern ESCAPE '!'
                ORDER BY b.beer_name, bi.cspc_code
                LIMIT 20
                """;

            await using var connection = db.GetConnection();
            await connection.OpenAsync(cancellationToken);
            await using var command = new MySqlConnector.MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@provinceId", provinceId);
            command.Parameters.AddWithValue("@searchPattern", searchPattern);

            var suggestions = new List<ProductSearchSuggestion>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                string Text(string column) => reader.IsDBNull(reader.GetOrdinal(column))
                    ? string.Empty : Convert.ToString(reader[column]) ?? string.Empty;
                var code = Text("cspc_code");
                var labelParts = productType == 1
                    ? new[] { Text("product_name"), Text("vintage"), Text("display_name"), code }
                    : new[] { Text("product_name"), code };
                var label = string.Join(" ", labelParts.Where(part => !string.IsNullOrWhiteSpace(part)));
                suggestions.Add(new ProductSearchSuggestion(reader.GetInt32("product_id"), label, code));
            }

            return suggestions;
        }

        public async Task<ProductCustomerSearchPage> SearchProductCustomers(
            ProductCustomerSearchRequest request, CancellationToken cancellationToken = default)
        {
            const int pageSize = 20;
            var sortBy = request.SortBy switch
            {
                "address" or "city" or "license" or "storeType" or "units" or "cases" or "assigned" => request.SortBy,
                _ => "customer"
            };
            var sortColumn = sortBy switch
            {
                "address" => "address",
                "city" => "c.billing_address_city",
                "license" => "c.licensee_number",
                "storeType" => "lk.license_name",
                "units" => "units",
                "cases" => "cases",
                "assigned" => "assigned_users",
                _ => "c.customer_name"
            };
            var startDate = new DateTime(request.Year, request.IsYtd ? 1 : request.Month!.Value, 1);
            var endDate = request.IsYtd ? startDate.AddYears(1) : startDate.AddMonths(1);
            var city = (request.City ?? string.Empty).Trim();
            var cityPattern = "%" + city.Replace("!", "!!").Replace("%", "!%")
                .Replace("_", "!_") + "%";
            var normalized = new ProductCustomerSearchRequest
            {
                ProductType = request.ProductType,
                ProvinceId = request.ProvinceId,
                CspcCode = request.CspcCode.Trim(),
                ProductName = (request.ProductName ?? string.Empty).Trim(),
                Year = request.Year,
                Month = request.IsYtd ? null : request.Month,
                IsYtd = request.IsYtd,
                StoreTypeId = request.StoreTypeId,
                UserId = request.UserId,
                City = city,
                SortBy = sortBy,
                Descending = request.Descending,
                Page = request.Page
            };

            const string salesWhere = """
                s.province_id = @provinceId AND s.product_id = @productType
                AND s.SKUA = @cspcCode
                AND s.sale_date >= @startDate AND s.sale_date < @endDate
                """;
            var customerWhere = """
                c.province_id = @provinceId AND c.deleted = 0
                AND lk.province_id = @provinceId
                """;
            if (request.StoreTypeId.HasValue) customerWhere += " AND c.lkup_store_type_id = @storeTypeId";
            if (request.UserId.HasValue) customerWhere += """
                 AND EXISTS (
                    SELECT 1 FROM users_customers uc
                    JOIN users u ON u.user_id = uc.user_id AND u.deleted = 0
                    WHERE uc.customer_id = c.customer_id AND uc.user_id = @userId AND uc.deleted = 0)
                """;
            if (city.Length > 0) customerWhere += " AND c.billing_address_city LIKE @cityPattern ESCAPE '!'";

            void AddFilters(MySqlConnector.MySqlCommand command)
            {
                command.Parameters.AddWithValue("@provinceId", request.ProvinceId);
                command.Parameters.AddWithValue("@productType", request.ProductType);
                command.Parameters.AddWithValue("@cspcCode", normalized.CspcCode);
                command.Parameters.AddWithValue("@startDate", startDate);
                command.Parameters.AddWithValue("@endDate", endDate);
                if (request.StoreTypeId.HasValue) command.Parameters.AddWithValue("@storeTypeId", request.StoreTypeId.Value);
                if (request.UserId.HasValue) command.Parameters.AddWithValue("@userId", request.UserId.Value);
                if (city.Length > 0) command.Parameters.AddWithValue("@cityPattern", cityPattern);
            }

            await using var connection = db.GetConnection();
            await connection.OpenAsync(cancellationToken);
            var countSql = $"""
                SELECT COUNT(DISTINCT s.customer_id)
                FROM ssds_sales s
                JOIN customers c ON c.customer_id = s.customer_id
                JOIN lkup_store_types lk ON lk.lkup_store_type_id = c.lkup_store_type_id
                WHERE {salesWhere} AND {customerWhere}
                """;
            await using var countCommand = new MySqlConnector.MySqlCommand(countSql, connection);
            AddFilters(countCommand);
            var totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            var page = Math.Clamp(request.Page, 1, totalPages);
            normalized.Page = page;

            var sql = $"""
                SELECT c.customer_id, c.customer_name,
                       CONCAT_WS(' - ', NULLIF(TRIM(c.billing_address_street_number), ''),
                                         NULLIF(TRIM(c.billing_address_street), '')) AS address,
                       c.billing_address_city AS city, c.licensee_number,
                       lk.license_name AS store_type,
                       totals.units, totals.cases,
                       (SELECT GROUP_CONCAT(DISTINCT NULLIF(TRIM(CONCAT_WS(' ', u.first_name, u.last_name)), '') SEPARATOR ', ')
                        FROM users_customers uc
                        JOIN users u ON u.user_id = uc.user_id AND u.deleted = 0
                        WHERE uc.customer_id = c.customer_id AND uc.deleted = 0) AS assigned_users
                FROM (
                    SELECT s.customer_id, SUM(COALESCE(s.unit_sales, 0)) AS units,
                           SUM(COALESCE(s.cases_sold, 0)) AS cases
                    FROM ssds_sales s
                    WHERE {salesWhere}
                    GROUP BY s.customer_id
                ) totals
                JOIN customers c ON c.customer_id = totals.customer_id
                JOIN lkup_store_types lk ON lk.lkup_store_type_id = c.lkup_store_type_id
                WHERE {customerWhere}
                ORDER BY {sortColumn} {(request.Descending ? "DESC" : "ASC")}, c.customer_id
                LIMIT @pageSize OFFSET @offset
                """;
            await using var command = new MySqlConnector.MySqlCommand(sql, connection);
            AddFilters(command);
            command.Parameters.AddWithValue("@pageSize", pageSize);
            command.Parameters.AddWithValue("@offset", (page - 1) * pageSize);

            var customers = new List<ProductCustomerSearchRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                string Text(string column) => reader.IsDBNull(reader.GetOrdinal(column))
                    ? string.Empty : Convert.ToString(reader[column]) ?? string.Empty;
                customers.Add(new ProductCustomerSearchRow(
                    reader.GetInt32("customer_id"), Text("customer_name"), Text("address"),
                    Text("city"), Text("licensee_number"), Text("store_type"),
                    Convert.ToInt64(reader["units"]), Convert.ToDecimal(reader["cases"]),
                    Text("assigned_users")));
            }

            return new ProductCustomerSearchPage(customers, normalized, page, pageSize, totalCount);
        }

        public async Task<CustomerSearchPage> searchCustomer(
            int search_by, int province_id, bool isStartWith, bool isOOB,
            int? store_type_id, int? user_id, string searchValue, int page,
            CancellationToken cancellationToken = default)
        {
            string searchColumn = search_by switch
            {
                0 => "c.customer_name",
                1 => "c.licensee_number",
                2 => "c.billing_address_street",
                3 => "c.billing_address_city",
                _ => throw new ArgumentOutOfRangeException(nameof(search_by))
            };

            var conditions = new List<string>
            {
                "c.province_id = @provinceId",
                "c.deleted = 0",
                "lk.province_id = @provinceId",
                $"{searchColumn} LIKE @searchPattern ESCAPE '!'"
            };
            if (isOOB) conditions.Add("c.status = 1");
            if (store_type_id.HasValue) conditions.Add("c.lkup_store_type_id = @storeTypeId");
            if (user_id.HasValue)
            {
                conditions.Add("""
                    EXISTS (SELECT 1 FROM users_customers uc
                            WHERE uc.customer_id = c.customer_id
                              AND uc.user_id = @userId
                              AND uc.deleted = 0)
                    """);
            }

            var whereClause = string.Join(" AND ", conditions);
            const string fromClause = "FROM customers c JOIN lkup_store_types lk ON lk.lkup_store_type_id = c.lkup_store_type_id";
            const int pageSize = 25;
            var escapedValue = (searchValue ?? string.Empty).Trim()
                .Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var searchPattern = (isStartWith ? string.Empty : "%") + escapedValue + "%";

            void AddFilters(MySqlConnector.MySqlCommand command)
            {
                command.Parameters.AddWithValue("@provinceId", province_id);
                command.Parameters.AddWithValue("@searchPattern", searchPattern);
                if (store_type_id.HasValue) command.Parameters.AddWithValue("@storeTypeId", store_type_id.Value);
                if (user_id.HasValue) command.Parameters.AddWithValue("@userId", user_id.Value);
            }

            await using var connection = db.GetConnection();
            await connection.OpenAsync(cancellationToken);

            await using var countCommand = new MySqlConnector.MySqlCommand($"SELECT COUNT(*) {fromClause} WHERE {whereClause}", connection);
            AddFilters(countCommand);
            var totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var sql = $"""
                SELECT c.customer_id, c.customer_name, lk.license_name,
                       c.licensee_number, c.phone_office1,
                       CONCAT_WS(' ', NULLIF(c.billing_address_street_number, ''),
                                      NULLIF(c.billing_address_street, ''),
                                      NULLIF(c.billing_address_city, '')) AS address,
                       (SELECT GROUP_CONCAT(DISTINCT NULLIF(TRIM(CONCAT_WS(' ', u.first_name, u.last_name)), '') SEPARATOR ', ')
                        FROM users_customers uc
                        JOIN users u ON u.user_id = uc.user_id AND u.deleted = 0
                        WHERE uc.customer_id = c.customer_id AND uc.deleted = 0) AS user_name
                {fromClause}
                WHERE {whereClause}
                ORDER BY c.customer_name, c.customer_id
                LIMIT @pageSize OFFSET @offset
                """;
            await using var command = new MySqlConnector.MySqlCommand(sql, connection);
            AddFilters(command);
            command.Parameters.AddWithValue("@pageSize", pageSize);
            command.Parameters.AddWithValue("@offset", (page - 1) * pageSize);

            var customers = new List<CustomerSearchRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                string Text(string column) => reader.IsDBNull(reader.GetOrdinal(column))
                    ? string.Empty : reader.GetString(column);
                customers.Add(new CustomerSearchRow(
                    reader.GetInt32("customer_id"), Text("customer_name"), Text("license_name"),
                    Text("licensee_number"), Text("phone_office1"), Text("address"),
                    Text("user_name")));
            }

            return new CustomerSearchPage(customers, page, pageSize, totalCount);
        }
    }

    public sealed record CustomerSearchRow(
        int CustomerId, string CustomerName, string StoreType, string LicenseNumber,
        string PhoneNumber, string Address, string AssignedTo);

    public sealed record ProductSearchSuggestion(int ProductId, string Label, string CspcCode);

    public sealed class ProductCustomerSearchRequest
    {
        public int ProductType { get; set; }
        public int ProvinceId { get; set; }
        public string CspcCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Year { get; set; }
        public int? Month { get; set; }
        public bool IsYtd { get; set; }
        public int? StoreTypeId { get; set; }
        public int? UserId { get; set; }
        public string City { get; set; } = string.Empty;
        public string SortBy { get; set; } = "customer";
        public bool Descending { get; set; }
        public int Page { get; set; } = 1;
    }

    public sealed record ProductCustomerSearchRow(
        int CustomerId, string CustomerName, string Address, string City,
        string LicenseNumber, string StoreType, long Units, decimal Cases,
        string AssignedUsers);

    public sealed record ProductCustomerSearchPage(
        IReadOnlyList<ProductCustomerSearchRow> Customers, ProductCustomerSearchRequest Query,
        int Page, int PageSize, int TotalCount)
    {
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    }

    public sealed record CustomerSearchPage(
        IReadOnlyList<CustomerSearchRow> Customers, int Page, int PageSize, int TotalCount)
    {
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    }
}
