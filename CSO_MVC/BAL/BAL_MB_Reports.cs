using ClosedXML.Excel;
using CSO_MVC.CSHelpers;
using CSO_MVC.DAL;

using System.Data;
using System.Net;

namespace CSO_MVC.BAL
{
    public class BAL_MB_Reports
    {
        public void Create_MB_Items_Detials_Sheet(XLWorkbook workbook,
                                                  DataTable dtItems
                                                  )
        {

            var detailsWorksheet = workbook.Worksheets.Add("MB Items");

            detailsWorksheet.SetShowGridLines(false)
                            .Style.Font.SetFontName("Aptos Narrow")
                                  .Font.SetFontSize(10)
                                  .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                                  .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

            int endCol = 14;
            int row = 1;
                        
            detailsWorksheet.Range(row, 1, row, endCol).Style.Font.SetBold(true)
                                                             .Font.SetFontColor(XLColor.White)
                                                             .Font.SetFontSize(11)
                                                             .Fill.SetBackgroundColor(XLColor.FromHtml("#0F243E"))
                                                             .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetOutsideBorderColor(XLColor.White)
                                                             .Border.SetInsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetInsideBorderColor(XLColor.White);

            var headers = new string[] { "Item Number","Status", "Listing", "Format", 
                                    "Retail Price", "Description", "Cases Available",
                                    "Bottles Available",   "Cases Allocated",     
                                    "Units Allocated", "P/O Number 1",    
                                    "P/O Due 1",   "P/O Total",   "TOTAL ON ORDER" };
            int i = 0;


            for (i = 0; i < headers.Length; i++) detailsWorksheet.Cell(row, i + 1).Value = headers[i];

            // Apply filter to header row
            detailsWorksheet.Range(row, 1, row, endCol).SetAutoFilter();
            detailsWorksheet.Row(row).Height = 30;

            // Items Details
              row++;

            foreach (DataRow dtRow in dtItems.Rows)
            {
                detailsWorksheet.Cell(row, 1).Value = CSHelper.ConvertToIntegerForExcel(dtRow["sku"]);
             
                detailsWorksheet.Cell(row, 2).Value = dtRow["status"].ToString();
                detailsWorksheet.Cell(row, 3).Value = CSHelper.ConvertToIntegerForExcel(dtRow["listing"].ToString());
                detailsWorksheet.Cell(row, 4).Value = CSHelper.ConvertToIntegerForExcel(dtRow["bottle_size"].ToString());

                //detailsWorksheet.Cell(row, 5).Value ="$"+CSHelper.ConvertToFloatForExcel(dtRow["retail_price"].ToString());
                detailsWorksheet.Cell(row, 5).Value = Math.Round(Convert.ToDecimal(dtRow["retail_price"]), 2);

                detailsWorksheet.Cell(row, 5).Style.NumberFormat.Format = "$#,##0.00";

                detailsWorksheet.Cell(row, 6).Value =dtRow["product_name"].ToString();

                detailsWorksheet.Cell(row, 7).Value = CSHelper.ConvertToIntegerForExcel(dtRow["ava_cases"].ToString());
                detailsWorksheet.Cell(row, 8).Value = CSHelper.ConvertToIntegerForExcel(dtRow["ava_bottles"].ToString());
                detailsWorksheet.Cell(row, 9).Value = CSHelper.ConvertToIntegerForExcel(dtRow["allo_cases"].ToString());
                detailsWorksheet.Cell(row, 10).Value = CSHelper.ConvertToIntegerForExcel(dtRow["allo_units"].ToString());
                detailsWorksheet.Cell(row, 11).Value = CSHelper.ConvertToIntegerForExcel(dtRow["po_number"].ToString());
                detailsWorksheet.Cell(row, 12).Value = CSHelper.ConvertToIntegerForExcel(dtRow["po_due"].ToString());
                detailsWorksheet.Cell(row, 13).Value = CSHelper.ConvertToIntegerForExcel(dtRow["po_total"].ToString());
                detailsWorksheet.Cell(row, 14).Value = CSHelper.ConvertToIntegerForExcel(dtRow["order_total"].ToString());

                detailsWorksheet.Range(row, 1, row, endCol).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetOutsideBorderColor(XLColor.Black)
                                                             .Border.SetInsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetInsideBorderColor(XLColor.Black);

                detailsWorksheet.Row(row).Height = 20;

                row++;
            }
            detailsWorksheet.Columns().AdjustToContents();

        }


        public void Create_MB_Store_Sales_Sheet(XLWorkbook workbook,
                                                 DataTable dtItems
                                                 )
        {

            var detailsWorksheet = workbook.Worksheets.Add("MB Store Sales");

            detailsWorksheet.SetShowGridLines(false)
                            .Style.Font.SetFontName("Aptos Narrow")
                                  .Font.SetFontSize(10)
                                  .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                                  .Alignment.SetVertical(XLAlignmentVerticalValues.Center);

            int endCol = 15;
            int row = 1;

            detailsWorksheet.Range(row, 1, row, endCol).Style.Font.SetBold(true)
                                                             .Font.SetFontColor(XLColor.White)
                                                             .Font.SetFontSize(11)
                                                             .Fill.SetBackgroundColor(XLColor.FromHtml("#0F243E"))
                                                             .Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetOutsideBorderColor(XLColor.White)
                                                             .Border.SetInsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetInsideBorderColor(XLColor.White);

          //  var headers = new string[] { "Customer Number","Costumer Name", "Item Number", "P1",         // 
          //  "P2"};

              int currentMonth = DateTime.Now.Month;

            int month = currentMonth;

            
            string[] monthNames = new string[12];
            int[] monthNumber = new int[12];

            // Set month column titles
            for (int mIndex = 0; mIndex < 12; mIndex++)
            {
                monthNames[mIndex] =
                    new DateTime(2000, month, 1).ToString("MMMM");

                monthNumber[mIndex] = month;
                month--;

                if (month == 0)
                    month = 12;
            }

            //for (int mIndex = 0; mIndex < 12; mIndex++)
            //{
            //    monthNames[mIndex] =
            //        new DateTime(2000, mIndex+1, 1).ToString("MMMM");


            //}

            var headers = new[]
                                {
                                    "Customer Number",
                                    "Customer Name",
                                    "Item Number"
                                }
                                .Concat(monthNames)
                                .ToArray();

            int i = 0;


            for (i = 0; i < headers.Length; i++)
            { 
                detailsWorksheet.Cell(row, i + 1).Value = headers[i]; 
                
            }

            // Apply filter to header row
            detailsWorksheet.Range(row, 1, row, endCol).SetAutoFilter();
            detailsWorksheet.Row(row).Height = 30;

            // Items Details
            row++;

            foreach (DataRow dtRow in dtItems.Rows)
            {
                detailsWorksheet.Cell(row, 1).Value = dtRow["customer_no"].ToString();

                detailsWorksheet.Cell(row, 2).Value = dtRow["customer_name"].ToString();
                detailsWorksheet.Cell(row, 3).Value = CSHelper.ConvertToIntegerForExcel(dtRow["sku"].ToString());
                // detailsWorksheet.Cell(row, 4).Value = CSHelper.ConvertToIntegerForExcel(dtRow["P1"].ToString());

                //for (int pIndex = 1; pIndex <= 12; pIndex++)
                //{
                //    detailsWorksheet.Cell(row, pIndex + 3).Value =
                //        CSHelper.ConvertToIntegerForExcel(dtRow[$"P{pIndex}"].ToString());
                //}

                for (int pIndex = 0; pIndex < 12; pIndex++)
                {
                    detailsWorksheet.Cell(row, pIndex + 4).Value =
                        CSHelper.ConvertToIntegerForExcel(dtRow[$"P{monthNumber[pIndex].ToString()}"].ToString());
                }

                detailsWorksheet.Range(row, 1, row, endCol).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetOutsideBorderColor(XLColor.Black)
                                                             .Border.SetInsideBorder(XLBorderStyleValues.Thin)
                                                             .Border.SetInsideBorderColor(XLColor.Black);

                detailsWorksheet.Row(row).Height = 20;

                row++;
            }



            //foreach (DataRow dtRow in dtItems.Rows)
            //{
            //    detailsWorksheet.Cell(row, 1).Value = dtRow["customer_no"].ToString();
            //    detailsWorksheet.Cell(row, 2).Value = dtRow["customer_name"].ToString();
            //    detailsWorksheet.Cell(row, 3).Value =
            //        CSHelper.ConvertToIntegerForExcel(dtRow["sku"].ToString());

            //    month = currentMonth;

            //    for (int j = 0; j < 12; j++)
            //    {
            //        int column = 5 + j;

            //        detailsWorksheet.Cell(row, column).Value =
            //            CSHelper.ConvertToIntegerForExcel(
            //                dtRow[$"P{month}"].ToString()
            //            );

            //        month--;

            //        if (month == 0)
            //            month = 12;
            //    }

            //    // your other formatting...

            //    row++;
            //}

            detailsWorksheet.Columns().AdjustToContents();

        }

    }
}
