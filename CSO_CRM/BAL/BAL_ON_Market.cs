namespace CSO_CRM.BAL
{
    public class BAL_ON_Market
    {
        public async Task<byte[]?> Download_Web_Data_By_Link(int filetype, string f_year = "", string f_week = "")
        {

            try
            {
                string url = "";
                if (filetype == 1) // on premise sales data
                {
                    f_week = int.Parse(f_week).ToString("D2");


                    //url = "https://sod.lcbo.com/api/download/Option%207b%20and%20Licensee%20Lookup%20" + f_year.ToString() + "/allw" + f_week.ToString() + "7b.zip";

                    // in 2026 , the link has changed to remove the year from the URL. The new link is as follows:
                    url = "https://sod.lcbo.com/api/download/Option%207b%20and%20Licensee%20Lookup" + "/allw" + f_week.ToString() + "7b.zip";

                }
                //else if (filetype == 2) // lcbo inventory
                //{
                //    url = "https://sod.lcbo.com/api/downloads/agent/1019/13/Edlyinventory1019FRI.zip";
                //}
                return await CSHelpers.CSHelper.Download_Data_By_Link(url);
            }
            catch (Exception ex)
            {
                // Log ex.Message here
                Console.WriteLine(ex.Message);
                return null;
            }
        }
    }
}
