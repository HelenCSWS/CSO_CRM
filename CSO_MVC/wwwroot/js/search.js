(() => {
    const form = document.getElementById("search-form");
    if (!form) return;

    const customerPanel = document.getElementById("customer-search");
    const productPanel = document.getElementById("product-search");

    function updateLayout() {
        const selectedMode = form.querySelector('input[name="search-mode"]:checked')?.value;
        customerPanel.hidden = selectedMode !== "customers";
        productPanel.hidden = selectedMode !== "products";

        form.querySelectorAll("[data-enables]").forEach((checkbox) => {
            const select = document.getElementById(checkbox.dataset.enables);
            if (select) select.disabled = !checkbox.checked;
        });
    }

    form.addEventListener("change", updateLayout);
    form.addEventListener("reset", () => requestAnimationFrame(updateLayout));
    form.addEventListener("submit", (event) => event.preventDefault());
    updateLayout();
})();
