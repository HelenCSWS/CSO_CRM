namespace CSO_MVC.CSHelpers
{
    public class CSHelper
    {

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

    }
}
