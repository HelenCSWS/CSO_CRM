namespace CSO_CRM.CSHelpers
{
    public class CSConst
    {
        public static readonly Dictionary<int, string> ProvinceInventory = new()
        {
            [5] = "on_lcbo_inventory",
            [3] = "mb_inventory",
            [1] = "BC_inventory"
        };

        public static readonly Dictionary<int, string> CityInventory = new()
        {
            [52] = "on_lcbo_inventory",
            [32] = "mb_inventory",
            [33] = "mb_items"
        };
    }
}
