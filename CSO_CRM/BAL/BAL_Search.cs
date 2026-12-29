using CSO_CRM.DAL;

namespace CSO_CRM.BAL;

public sealed class BAL_Search(DAL_Search search)
{
    public Task<IReadOnlyList<ProductSearchSuggestion>> SearchProductSuggestions(
        int productType, int provinceId, string term, bool startsWith,
        CancellationToken cancellationToken = default) =>
        search.SearchProductSuggestions(productType, provinceId, term, startsWith, cancellationToken);

    public Task<ProductCustomerSearchPage> SearchProductCustomers(
        ProductCustomerSearchRequest request, CancellationToken cancellationToken = default) =>
        search.SearchProductCustomers(request, cancellationToken);

    public Task<CustomerSearchPage> searchCustomer(
        int search_by, int province_id, bool isStartWith, bool isOOB,
        int? store_type_id, int? user_id, string searchValue, int page,
        CancellationToken cancellationToken = default) =>
        search.searchCustomer(search_by, province_id, isStartWith, isOOB,
            store_type_id, user_id, searchValue, page, cancellationToken);
}
