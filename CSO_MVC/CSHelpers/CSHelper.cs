using DocumentFormat.OpenXml.Office2016.Excel;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;

namespace CSO_MVC.CSHelpers
{
    public class ProcessFileResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";

        public string import_date { get; set; } = "";
    }

    public class CSHelper
    {
        
        public static int GetWeekOfYear(DateTime date)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;

            return culture.Calendar.GetWeekOfYear(
                date,
                CalendarWeekRule.FirstFourDayWeek,
                DayOfWeek.Monday);
        }
        public static string FormatPostalCode(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            // Remove all spaces
            string cleaned = input.Replace(" ", "");

            // If length is 3 or less, just return it
            if (cleaned.Length <= 3)
                return cleaned;

            // Insert space after the 3rd character
            return cleaned.Substring(0, 3) + " " + cleaned.Substring(3);
        }

        /**
         * Downloads a web file by its link.
         * @param filetype The type of the file to download.
         * filetype: 1: on premise sales data; 2: lcbo inventory
         * @param f_year The year for the file. only used when filetype is "1".
         * @param f_week The week for the file.
         * @return A task that represents the asynchronous operation and returns the downloaded file as a byte array, or null if the operation fails.
         */
        public static async Task<byte[]?> Download_LCBO_Sales_Data_By_Link(int filetype, string f_year="", string f_week="")
        {
            try
            {
                string url = "";
                if (filetype == 1) // on premise sales data
                {
                    f_week = int.Parse(f_week).ToString("D2");

                    url = "https://sod.lcbo.com/api/download/Option%207b%20and%20Licensee%20Lookup%20" + f_year.ToString() + "/allw" + f_week.ToString() + "7b.zip";
                }
                else if(filetype == 2) // lcbo inventory
                {
                    url = "https://sod.lcbo.com/api/downloads/agent/1019/13/Edlyinventory1019FRI.zip";
                }

                using (var client = new HttpClient())
                {
                    string auth = Convert.ToBase64String(Encoding.ASCII.GetBytes("XTCSW:ONCS3"));
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);

                    var response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                        return null;

                    return await response.Content.ReadAsByteArrayAsync();
                }
            }
            catch (Exception ex)
            {
                // Log ex.Message here
                Console.WriteLine(ex.Message);
                return null;
            }
        }


        public static async Task<byte[]?> Download_Data_By_Link_org(string web_link)
        {
            try
            {  
                using (var client = new HttpClient())
                {
                    string auth = Convert.ToBase64String(Encoding.ASCII.GetBytes("XTCSW:ONCS3"));
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);

                    var response = await client.GetAsync(web_link);

                    if (!response.IsSuccessStatusCode)
                        return null;

                    return await response.Content.ReadAsByteArrayAsync();
                }
            }
            catch (Exception ex)
            {
                // Log ex.Message here
                Console.WriteLine(ex.Message);
                return null;
            }
        }

        public static async Task<byte[]?> Download_Data_By_Link(string web_link)
        {
            try
            {
                var handler = new HttpClientHandler
                {
                    AllowAutoRedirect = false
                };

                using (var client = new HttpClient(handler))
                {
                    string auth = Convert.ToBase64String(
                        Encoding.ASCII.GetBytes("XTCSW:ONCS3"));

                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Basic", auth);

                    var response = await client.GetAsync(web_link);

                    Console.WriteLine($"Status Code: {(int)response.StatusCode} {response.StatusCode}");
                    Console.WriteLine($"Content Type: {response.Content.Headers.ContentType}");
                    Console.WriteLine($"Content Length: {response.Content.Headers.ContentLength}");

                    if (response.Headers.Location != null)
                    {
                        Console.WriteLine($"Redirect Location: {response.Headers.Location}");
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        string errorContent = await response.Content.ReadAsStringAsync();

                        Console.WriteLine($"Response: {errorContent}");

                        return null;
                    }

                    return await response.Content.ReadAsByteArrayAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        public static string GetStringFromTxt(string[] cols, int index)
        {
            return index < cols.Length ? cols[index].Trim() : "";
        }

        public static int GetIntFromTxt(string[] cols, int index)
        {
            if (index >= cols.Length)
                return 0;

            int.TryParse(cols[index].Replace(",", "").Trim(), out int value);
            return value;
        }

        public static decimal GetDecimalFromTxt(string[] cols, int index)
        {
            if (index >= cols.Length)
                return 0;

            decimal.TryParse(
                cols[index].Replace("$", "").Replace(",", "").Trim(),
                out decimal value);

            return value;
        }

        public static DateTime? GetDateFromTxt(string[] cols, int index)
        {
            if (index >= cols.Length)
                return null;

            if (DateTime.TryParse(cols[index].Trim(), out DateTime dt))
                return dt;

            return null;
        }


        public static string ExtractEscapedQuotedValue(string s)
        {
            return s.StartsWith("\\\"") && s.EndsWith("\\\"")
                ? s.Substring(2, s.Length - 4)
                : s;
        }

        public static int ConvertToIntegerForExcel(object value)
        {
            if (value == null || value == DBNull.Value)
                return 0;

            return int.TryParse(value.ToString(), out int result) ? result : 0;
        }

        public static float ConvertToFloatForExcel(object value)
        {
            if (value == null || value == DBNull.Value)
                return 0f;

            return float.TryParse(value.ToString(), out float result)
                ? result
                : 0f;
        }
    }
}
