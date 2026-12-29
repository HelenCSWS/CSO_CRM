(() => {
    const form = document.getElementById("search-form");
    if (!form) return;

    const customerPanel = document.getElementById("customer-search");
    const productPanel = document.getElementById("product-search");
    const content = document.getElementById("search-content");
    const provinceSelect = document.getElementById("login_province");
    const productYear = document.getElementById("product-year");
    const productMonth = document.getElementById("product-month");
    const productYtd = document.getElementById("product-ytd");
    const productType = document.getElementById("product-type");
    const productSearchTerm = document.getElementById("product-search-term");
    const productCspcCode = document.getElementById("product-cspc-code");
    const productSuggestions = document.getElementById("product-search-suggestions");
    const productStartsWith = document.getElementById("product-starts-with");
    const productStatus = document.getElementById("product-search-status");
    let currentSearch = null;
    let suggestionTimer = null;
    let suggestionRequest = null;
    let activeSuggestion = -1;

    function hideProductSuggestions() {
        productSuggestions.hidden = true;
        productSearchTerm.setAttribute("aria-expanded", "false");
        productSearchTerm.removeAttribute("aria-activedescendant");
        activeSuggestion = -1;
    }

    function clearProductSuggestions() {
        clearTimeout(suggestionTimer);
        suggestionRequest?.abort();
        suggestionRequest = null;
        productSuggestions.replaceChildren();
        hideProductSuggestions();
    }

    function renderProductSuggestions(suggestions) {
        productSuggestions.replaceChildren(...suggestions.map(({ productId, label, cspcCode }, index) => {
            const option = document.createElement("li");
            option.id = `product-suggestion-${index}`;
            option.setAttribute("role", "option");
            option.setAttribute("aria-selected", "false");
            option.dataset.productId = productId;
            option.dataset.cspcCode = cspcCode;
            option.textContent = label;
            return option;
        }));
        productSuggestions.hidden = suggestions.length === 0;
        productSearchTerm.setAttribute("aria-expanded", String(suggestions.length > 0));
        activeSuggestion = -1;
    }

    function chooseProductSuggestion(option) {
        productSearchTerm.value = option.textContent;
        productCspcCode.value = option.dataset.cspcCode;
        clearProductSuggestions();
        productSearchTerm.focus();
    }

    function setActiveProductSuggestion(index) {
        const options = [...productSuggestions.children];
        activeSuggestion = index;
        options.forEach((option, optionIndex) => {
            option.setAttribute("aria-selected", String(optionIndex === index));
        });
        productSearchTerm.setAttribute("aria-activedescendant", options[index].id);
        options[index].scrollIntoView({ block: "nearest" });
    }

    function scheduleProductSuggestions() {
        clearProductSuggestions();
        if (productSearchTerm.value.trim().length < 3 || !provinceSelect?.value || productPanel.hidden) return;
        suggestionTimer = setTimeout(loadProductSuggestions, 250);
    }

    async function loadProductSuggestions() {
        const term = productSearchTerm.value.trim();
        if (term.length < 3) return;
        const productTypeId = productType.value;
        const provinceId = provinceSelect.value;
        const startsWith = productStartsWith.checked;
        const request = new AbortController();
        suggestionRequest = request;
        const query = new URLSearchParams({ productType: productTypeId, provinceId, term, startsWith });

        try {
            const response = await fetch(`${content.dataset.productSuggestionsUrl}?${query}`, {
                signal: request.signal,
                headers: { Accept: "application/json" }
            });
            if (!response.ok) throw new Error("Could not load product suggestions.");
            const suggestions = await response.json();
            if (request.signal.aborted || productSearchTerm.value.trim() !== term ||
                productType.value !== productTypeId || provinceSelect.value !== provinceId ||
                productStartsWith.checked !== startsWith) return;
            if (document.activeElement !== productSearchTerm || productPanel.hidden) return;
            renderProductSuggestions(suggestions);
        } catch (error) {
            if (error.name !== "AbortError") showError(error.message);
        } finally {
            if (suggestionRequest === request) suggestionRequest = null;
        }
    }

    function updateLayout() {
        const selectedMode = form.querySelector('input[name="search-mode"]:checked')?.value;
        customerPanel.hidden = selectedMode !== "customers";
        productPanel.hidden = selectedMode !== "products";

        form.querySelectorAll("[data-enables]").forEach((checkbox) => {
            const select = document.getElementById(checkbox.dataset.enables);
            if (select) select.disabled = !checkbox.checked;
        });
        productYear.disabled = productYear.options.length === 0;
        productMonth.disabled = productYtd.checked || productMonth.options.length === 0;
    }

    form.addEventListener("change", (event) => {
        updateLayout();
        if (event.target === productYear) loadProductMonths();
        if (event.target === productType) {
            productSearchTerm.value = "";
            productCspcCode.value = "";
        }
        if (productPanel.contains(event.target)) productStatus.hidden = true;
        if (event.target === productType || event.target === productStartsWith ||
            event.target.name === "search-mode") scheduleProductSuggestions();
    });
    form.addEventListener("reset", () => requestAnimationFrame(() => {
        clearProductSuggestions();
        productStatus.hidden = true;
        updateLayout();
    }));
    productSearchTerm.addEventListener("input", () => {
        productCspcCode.value = "";
        productStatus.hidden = true;
        scheduleProductSuggestions();
    });
    productSearchTerm.addEventListener("keydown", (event) => {
        if (productSuggestions.hidden) return;
        const options = [...productSuggestions.children];
        if (event.key === "ArrowDown" || event.key === "ArrowUp") {
            event.preventDefault();
            const direction = event.key === "ArrowDown" ? 1 : -1;
            setActiveProductSuggestion((activeSuggestion + direction + options.length) % options.length);
        } else if (event.key === "Enter" && activeSuggestion >= 0) {
            event.preventDefault();
            chooseProductSuggestion(options[activeSuggestion]);
        } else if (event.key === "Escape") {
            hideProductSuggestions();
        }
    });
    productSearchTerm.addEventListener("focus", () => {
        if (productSuggestions.children.length > 0) {
            productSuggestions.hidden = false;
            productSearchTerm.setAttribute("aria-expanded", "true");
        }
    });
    productSuggestions.addEventListener("click", (event) => {
        const option = event.target.closest('[role="option"]');
        if (option) chooseProductSuggestion(option);
    });
    document.addEventListener("pointerdown", (event) => {
        if (!event.target.closest(".product-search-term-group")) hideProductSuggestions();
    });
    form.addEventListener("submit", (event) => {
        event.preventDefault();
        startSearch();
    });
    document.getElementById("search-submit").addEventListener("click", startSearch);
    document.getElementById("product-search-submit").addEventListener("click", startProductSearch);

    function startSearch() {
        if (form.querySelector('input[name="search-mode"]:checked')?.value !== "customers") {
            startProductSearch();
            return;
        }

        currentSearch = new URLSearchParams({
            searchBy: form.querySelector('input[name="search-field"]:checked').value,
            provinceId: provinceSelect.value,
            isStartWith: document.getElementById("starts-with").checked,
            isOOB: document.getElementById("out-of-business").checked,
            searchValue: document.getElementById("search-term").value.trim()
        });
        if (document.getElementById("filter-store-type").checked) {
            currentSearch.set("storeTypeId", document.getElementById("store-type").value);
        }
        if (document.getElementById("filter-assigned-to").checked) {
            currentSearch.set("userId", document.getElementById("user_id").value);
        }
        loadPage(1);
    }

    async function loadPage(page) {
        if (!currentSearch) return;
        const query = new URLSearchParams(currentSearch);
        query.set("page", page);
        try {
            const response = await fetch(`${content.dataset.resultsUrl}?${query}`, {
                headers: { Accept: "text/html" }
            });
            if (!response.ok) throw new Error("Could not load search results.");
            content.innerHTML = await response.text();
            content.scrollIntoView({ block: "start" });
        } catch (error) {
            showError(error.message);
        }
    }

    function showError(message) {
        let alert = content.querySelector("[data-search-error]");
        if (!alert) {
            alert = document.createElement("p");
            alert.dataset.searchError = "";
            alert.setAttribute("role", "alert");
            content.prepend(alert);
        }
        alert.textContent = message;
    }

    content.addEventListener("click", (event) => {
        const pageButton = event.target.closest("[data-page]");
        if (pageButton && !pageButton.disabled) loadPage(pageButton.dataset.page);
        if (event.target.closest("#customer-results-close")) {
            window.location.href = content.dataset.searchUrl;
        }
    });

    provinceSelect?.addEventListener("change", async () => {
        clearProductSuggestions();
        productSearchTerm.value = "";
        productCspcCode.value = "";
        if (!form.isConnected && currentSearch) {
            currentSearch.set("provinceId", provinceSelect.value);
            currentSearch.delete("storeTypeId");
            currentSearch.delete("userId");
            loadPage(1);
            return;
        }
        try {
            const selectedProvince = provinceSelect.value;
            const query = new URLSearchParams({ provinceId: selectedProvince });
            const response = await fetch(`${content.dataset.optionsUrl}?${query}`);
            if (!response.ok) throw new Error("Could not load province filters.");
            const options = await response.json();
            if (provinceSelect.value !== selectedProvince) return;
            fillSelect(document.getElementById("store-type"), options.storeTypes);
            fillSelect(document.getElementById("user_id"), options.users);
            fillSelect(document.getElementById("product-store-type"),
                [{ value: "", label: "All" }, ...options.storeTypes]);
            fillSelect(document.getElementById("product-user-id"),
                [{ value: "", label: "All" }, ...options.users]);
            fillSelect(productYear, options.years.map((year) => ({ value: year, label: year })));
            fillSelect(productMonth, monthOptions(options.months));
            updateLayout();
        } catch (error) {
            showError(error.message);
        }
    });

    function fillSelect(select, options) {
        select.replaceChildren(...options.map(({ value, label }) => new Option(label, value)));
    }

    function showProductStatus(message) {
        productStatus.textContent = message;
        productStatus.hidden = false;
    }

    function startProductSearch() {
        if (form.querySelector('input[name="product-search-mode"]:checked')?.value !== "purchased") {
            showProductStatus("Total sales results are not available yet.");
            return;
        }
        if (!productYear.value || (!productYtd.checked && !productMonth.value)) {
            showProductStatus("Choose a valid sales period.");
            return;
        }

        const productName = productSearchTerm.value.trim();
        const cspcCode = productCspcCode.value.trim() ||
            (/^\d{3,10}$/.test(productName) ? productName : "");
        if (!cspcCode) {
            showProductStatus("Select a product from the suggestions or enter its CSPC code.");
            productSearchTerm.focus();
            return;
        }

        const query = new URLSearchParams({
            productType: productType.value,
            provinceId: provinceSelect.value,
            cspcCode,
            productName,
            year: productYear.value,
            isYtd: productYtd.checked,
            city: document.getElementById("product-city").value.trim()
        });
        if (!productYtd.checked) query.set("month", productMonth.value);
        const storeTypeId = document.getElementById("product-store-type").value;
        const userId = document.getElementById("product-user-id").value;
        if (storeTypeId) query.set("storeTypeId", storeTypeId);
        if (userId) query.set("userId", userId);
        window.location.assign(`${content.dataset.productResultsUrl}?${query}`);
    }

    function monthOptions(months) {
        return months.map((month) => ({
            value: month,
            label: new Intl.DateTimeFormat("en-US", { month: "long" }).format(new Date(2000, month - 1, 1))
        }));
    }

    async function loadProductMonths() {
        const year = productYear.value;
        const provinceId = provinceSelect.value;
        if (!year) {
            productMonth.replaceChildren();
            updateLayout();
            return;
        }
        try {
            const query = new URLSearchParams({ year, provinceId });
            const response = await fetch(`${content.dataset.monthsUrl}?${query}`);
            if (!response.ok) throw new Error("Could not load sales months.");
            const months = await response.json();
            if (productYear.value !== year || provinceSelect.value !== provinceId) return;
            fillSelect(productMonth, monthOptions(months));
            updateLayout();
        } catch (error) {
            showError(error.message);
        }
    }
    const backQuery = new URLSearchParams(window.location.search);
    if (backQuery.get("mode") === "products") {
        form.querySelector('input[name="search-mode"][value="products"]').checked = true;
        const selectExisting = (select, value) => {
            if (value && [...select.options].some((option) => option.value === value)) select.value = value;
        };
        selectExisting(productType, backQuery.get("productType"));
        selectExisting(document.getElementById("product-store-type"), backQuery.get("storeTypeId"));
        selectExisting(document.getElementById("product-user-id"), backQuery.get("userId"));
        selectExisting(productYear, backQuery.get("year"));
        productYtd.checked = backQuery.get("isYtd")?.toLowerCase() === "true";
        productSearchTerm.value = backQuery.get("productName") || "";
        productCspcCode.value = backQuery.get("cspcCode") || "";
        document.getElementById("product-city").value = backQuery.get("city") || "";
        if (backQuery.has("year")) {
            loadProductMonths().then(() => selectExisting(productMonth, backQuery.get("month")));
        }
    }
    updateLayout();
})();
