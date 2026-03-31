// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

function toDateInputValue(date) {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
}

const today = new Date();
const firstDayOfMonth = new Date(today.getFullYear(), today.getMonth(), 1);

document.getElementById('cp_from').value = toDateInputValue(firstDayOfMonth);
document.getElementById('cp_to').value = toDateInputValue(today);

//$('#csws_products').select2({
//    placeholder: '-- Select Product --',
//    allowClear: true,
//    width: '300px'
//});

document.getElementById('view_report').addEventListener('click', function () {
    const fromDate = document.getElementById('cp_from').value;
    const toDate = document.getElementById('cp_to').value;
    const estateId = document.getElementById('csws_products').value || 0;

    window.location.href =
        `/Reports/DownloadSalesReport?estate_id=${estateId}&fromDate=${fromDate}&toDate=${toDate}`;
});

document.getElementById('create_report').addEventListener('click', function () {
    const fromDate = document.getElementById('cp_from').value;
    const toDate = document.getElementById('cp_to').value;
    const estateId = document.getElementById('csws_products').value || 0;

    fetch(`/Reports/CreateOrders?estate_id=${estateId}&fromDate=${fromDate}&toDate=${toDate}`)
        .then(r => r.json())
        .then(data => {
            if (data && data.success) {
                alert(`Orders loaded: ${data.count}`);
            } else {
                alert('Failed to load orders');
            }
        })
        .catch(() => alert('Request error'));
});
