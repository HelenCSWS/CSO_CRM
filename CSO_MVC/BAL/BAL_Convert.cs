using Microsoft.VisualBasic.FileIO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CSO_MVC.BAL
{
    public class BAL_Convert
    {
        public (bool Success, string Message) ProcessImportInfoCsv(string contentRootPath)
        {
            string inputPath = Path.Combine(contentRootPath, "Resources", "Input", "ImportInfo.csv");
            string outputDirectory = Path.Combine(contentRootPath, "Resources", "Output");
            string outputPath = Path.Combine(outputDirectory, "OutputInfo.csv");
            string temporaryPath = Path.Combine(outputDirectory, $"OutputInfo.{Guid.NewGuid():N}.tmp");

            try
            {
                if (!File.Exists(inputPath))
                {
                    return (false, "ImportInfo.csv was not found.");
                }

                Directory.CreateDirectory(outputDirectory);
                using var parser = new TextFieldParser(inputPath, new UTF8Encoding(false, true))
                {
                    HasFieldsEnclosedInQuotes = true,
                    TrimWhiteSpace = false
                };
                parser.SetDelimiters(",");

                string[]? headers = parser.ReadFields();
                if (headers == null)
                {
                    return (false, "ImportInfo.csv is empty.");
                }

                int numberIndex = Array.IndexOf(headers, "cc_number");
                int digitCodeIndex = Array.IndexOf(headers, "cc_digit_code");
                if (numberIndex < 0 || digitCodeIndex < 0)
                {
                    return (false, "ImportInfo.csv is missing a required column.");
                }

                using (var writer = new StreamWriter(temporaryPath, false, new UTF8Encoding(false)))
                {
                    WriteCsvRow(writer, headers);
                    while (!parser.EndOfData)
                    {
                        string[]? fields = parser.ReadFields();
                        if (fields == null || fields.Length != headers.Length)
                        {
                            return (false, "ImportInfo.csv contains a row with an incorrect number of columns.");
                        }

                        fields[numberIndex] = DecodeBase64Twice(fields[numberIndex]);
                        fields[digitCodeIndex] = DecodeBase64Twice(fields[digitCodeIndex]);
                        WriteCsvRow(writer, fields);
                    }
                }

                File.Move(temporaryPath, outputPath, true);
                return (true, "ImportInfo.csv was converted successfully to OutputInfo.csv.");
            }
            catch (FormatException)
            {
                return (false, "ImportInfo.csv contains an invalid encoded value.");
            }
            catch (DecoderFallbackException)
            {
                return (false, "ImportInfo.csv contains invalid UTF-8 text.");
            }
            catch (MalformedLineException)
            {
                return (false, "ImportInfo.csv contains malformed CSV data.");
            }
            catch (IOException)
            {
                return (false, "ImportInfo.csv could not be read or OutputInfo.csv could not be written.");
            }
            catch (UnauthorizedAccessException)
            {
                return (false, "Access to the input or output CSV file was denied.");
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        public static string DecodeBase64Twice(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            var utf8 = new UTF8Encoding(false, true);
            string once = utf8.GetString(Convert.FromBase64String(value));
            return utf8.GetString(Convert.FromBase64String(once));
        }

        private static void WriteCsvRow(StreamWriter writer, IEnumerable<string> fields)
        {
            writer.WriteLine(string.Join(",", fields.Select(field => $"\"{field.Replace("\"", "\"\"")}\"")));
        }
    }
}
