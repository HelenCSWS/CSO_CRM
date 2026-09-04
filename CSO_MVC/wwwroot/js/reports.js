// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
console.log("loading the js file ...");


function toDateInputValue(date) {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
}

// Only set default dates when SalesReports view is loaded (inputs exist)
document.addEventListener('DOMContentLoaded', function() {
  //  console.log('reports.js: DOMContentLoaded');
    var cpFromEl = document.getElementById('cp_from');
    var cpToEl = document.getElementById('cp_to');
    if (cpFromEl && cpToEl) {
        console.log('reports.js: SalesReports inputs found, setting default dates');
        const today = new Date();
        const firstDayOfMonth = new Date(today.getFullYear(), today.getMonth(), 1);
        cpFromEl.value = toDateInputValue(firstDayOfMonth);
        cpToEl.value = toDateInputValue(today);
        // register buttons only on SalesReports view
        var viewBtn = document.getElementById('view_report');
        if (viewBtn) {
            console.log('reports.js: registering view_report click handler');
            viewBtn.addEventListener('click', function () {
                console.log('reports.js: view_report clicked');
                const fromDate = document.getElementById('cp_from').value;
                const toDate = document.getElementById('cp_to').value;
                const estateId = document.getElementById('csws_products').value || 0;

                window.location.href =
                    `/Reports/DownloadSalesReport?estate_id=${estateId}&fromDate=${fromDate}&toDate=${toDate}`;
            });
        }

        var createBtn = document.getElementById('create_report');
        if (createBtn) {
            console.log('reports.js: registering create_report click handler');
            createBtn.addEventListener('click', function () {
                console.log('reports.js: create_report clicked');
                const fromDate = document.getElementById('cp_from').value;
                const toDate = document.getElementById('cp_to').value;
                const estateId = document.getElementById('csws_products').value || 0;

                fetch(`/Reports/CreateOrders?estate_id=${estateId}&fromDate=${fromDate}&toDate=${toDate}`)
                    .then(r => r.json())
                    .then(data => {
                        console.log('reports.js: CreateOrders response', data);
                        if (data && data.success) {
                            alert(`Orders loaded: ${data.count}`);
                        } else {
                            alert('Failed to load orders');
                        }
                    })
                    .catch((err) => { console.error('reports.js: CreateOrders fetch error', err); alert('Request error'); });
            });
        }
    }
});

// need to be fixed when BC reports are on
$(function () {
     var $province = $('#province_id');
    var $year = $('#sale_year');
    var $month = $('#sale_month');
    var $reportType = $('#report_type');

    function populateYears(provinceId) {
      //  console.log('reports.js: populateYears for province', provinceId);
        $year.empty();
        $month.empty();
        $.getJSON('/Reports/GetMarketSalePeriod', { provinceId: provinceId })

            .done(function (years) {
                console.log('reports.js: GetMarketSalePeriod years response', years);
                // Normalize to numbers
                var now = new Date();
                var currentYearNum = now.getFullYear();
                years = (years || []).map(function(v){ return Number(v); }).filter(function(n){ return !isNaN(n); });

                // sort descending (newer to older)
                years.sort(function(a,b){ return b - a; });

                // append options in sorted order
                $.each(years, function(i, y) { $year.append($('<option/>').val(y).text(y)); });

                // choose selected year: prefer current year if available, otherwise pick newest available
                var selectedYear;
                if (years.indexOf(currentYearNum) !== -1) selectedYear = currentYearNum;
                else if (years.length > 0) selectedYear = years[0];
                else selectedYear = currentYearNum; // fallback

                $year.val(String(selectedYear));

                // load months for the selected year
                populateMonths(provinceId, String(selectedYear));
            });
    }

    function populateReportTypes(provinceId) {
        if (!$reportType || $reportType.length === 0) return;
        $reportType.empty();
        var pid = String(provinceId);
        if (pid === '1') {
            $reportType.append($('<option/>').val('1').text('Licensee Stores'));
            $reportType.append($('<option/>').val('2').text('BCLDB Stores'));
            $reportType.append($('<option/>').val('3').text('BCLDB and Regular'));
        } else if (pid === '2') {
            $reportType.append($('<option/>').val('1').text('Alberta Licensee'));
        } else {
            // leave empty or add a default placeholder
            $reportType.append($('<option/>').val('').text(''));
        }
    }

    function populateMonths(provinceId, year) {
        console.log('reports.js: populateMonths for province,year', provinceId, year);
        $month.empty();
        if (!year) return;
        $.getJSON('/Reports/GetMarketSalePeriod', { provinceId: provinceId, year: year }) 
            .done(function(months) {
                console.log('reports.js: GetMarketSalePeriod months response', months);
                $.each(months, function(i, m) { $month.append($('<option/>').val(m).text(m)); });

                // choose default month:
                // - if selected year is current year -> default to current month (if available)
                // - otherwise default to January (1) if available, else first available month
                var now = new Date();
                var currentYear = String(now.getFullYear());
                var currentMonth = String(now.getMonth() + 1);

                if (String(year) === currentYear) {
                    if ($month.find('option[value="' + currentMonth + '"]').length) {
                        $month.val(currentMonth);
                    } else if ($month.find('option').length) {
                        // fallback to first available month
                        $month.val($month.find('option').first().val());
                    }
                } else {
                    if ($month.find('option[value="1"]').length) {
                        $month.val('1');
                    } else if ($month.find('option').length) {
                        $month.val($month.find('option').first().val());
                    }
                }
            });
    }

    $province.on('change', function() { var pid = $(this).val(); populateYears(pid); populateReportTypes(pid); });
    $year.on('change', function() { populateMonths($province.val(), $(this).val()); });

    // initial load
    if ($province.length) {
        var initialPid = $province.val();
        populateYears(initialPid);
        populateReportTypes(initialPid);
    }

    // ── View Report button → download Market Sales Excel ──
    $('#view_sales_report').on('click', function () {
        var provinceId = $province.val();
        var saleYear = $year.val();
        var saleMonth = $month.val();
        var reportType = $reportType.val();

        if (!saleYear || !saleMonth || !reportType) {
            alert('Please select year, month and report type.');
            return;
        }

        window.location.href =
            '/Reports/DownloadMarketSalesReport' +
            '?sale_year=' + saleYear +
            '&sale_month=' + saleMonth +
            '&report_type=' + reportType +
            '&province_id=' + provinceId;
    });
});



$("#download-report").on("click", function (e) {
  //  alert("click on me!");
    let report_type = $(this).data("report-type");
    let controller_url = '/Reports/GetLCBOInventory';
    let filename = 'Ontario Product Distribution - ';

    console.log(report_type)
    // mb store distribution
    if (report_type == 32) {
        controller_url = '/Reports/GetMBLInventory';
        filename = 'Manitoba Product Distribution - ';
    }
    else if (report_type == 33) {
        controller_url = '/Reports/GET_MB_Items_Report';
        filename = 'Manitoba Items ';
    }
    else if (report_type == 34) {
        controller_url = '/Reports/GET_MB_Store_Sales_Report';
        filename = 'Manitoba Store Sales ';
    }

    
   // return;
    e.preventDefault();
    $('body').css('cursor', 'wait');
    $.ajax({
        url: controller_url,
        type: 'POST',
        xhrFields: {
            responseType: 'blob' // Required for file download
        },
        success: function (data) {
            // console.log("data sucessed");

            $('body').css('cursor', 'default');

            const blob = new Blob([data], {
                type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
            });

            const url = window.URL.createObjectURL(blob);

            let reportDate = $("#sp_importdate").text().trim();
           // console.log("date: ", $("#sp_importdate").text());
            const a = document.createElement('a');
            a.href = url;
            a.download = filename + reportDate + '.xlsx'; // file name
            document.body.appendChild(a);
            a.click();

            window.URL.revokeObjectURL(url); // cleanup

        },
        error: function (err) {
            $('body').css('cursor', 'default');
            // console.error('Download failed', err);
        }
    });
});