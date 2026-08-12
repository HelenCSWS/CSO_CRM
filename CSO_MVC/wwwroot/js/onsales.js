$(document).ready(function () {
    $("#form_message").hide();
        
    $("#import_lcbo_sales").on("click", function (e) {


        if(!isValidImportForm()) return;

        


        $('body').css('cursor', 'wait');
        e.preventDefault(); // Prevents default form behavior

        var form = $("#frmLCBOFiscal");

        $("#form_holder").hide();
        $("#form_message").show();
        
        $.ajax({
            url: form.attr("action"),
            type: "POST",
            data: form.serialize(),
            success: function (data) {
                $('body').css('cursor', 'default');

                $("#form_holder").show();
                $("#form_message").hide();
          /**
           *
           * 
           * 
           * 
           * 
           * 
           * 
           * 
           */
                if (data && data.newItems) {

                  //  alert("Data processed successfully!");
                  
                    // Example: Loop through the new items returned from the controller
                    // Display new customers/products if present
                    if (data.newItems) {
                        console.log('newItems:', data.newItems);
                        const newItems = data.newItems;
                        const newItemsContainer = document.getElementById('new-items-container');
                        const hasCustomers = newItems.newCustomers && newItems.newCustomers.length > 0;

                        console.log("hasCustomers", hasCustomers);
                        const hasProducts = newItems.newProducts && newItems.newProducts.length > 0;

                        if (hasCustomers || hasProducts) {
                            // Render items using Razor on the server
                            renderNewItems(newItems, newItemsContainer);
                            console.log("has c and p");
                        } else {
                            // Show "no items" message
                            newItemsContainer.style.display = 'block';
                            document.getElementById('no-items-message').style.display = 'block';
                            document.getElementById('items-display').style.display = 'none';

                            console.log("no new c and p");
                        }
                    } else {
                        console.log('No newItems in data:');
                    }

                } else {
                    // Catches instances where response layout isn't what we expect
                  //  alert("Processing failed or returned unexpected data format.");
                    $('body').css('cursor', 'default');
                    $("#form_holder").show();
                    $("#form_message").hide();
                    //    $("#form_holder *").prop("disabled", false);
                }
            },
            error: function (xhr, status, error) {
                $('body').css('cursor', 'default');
                $("#form_holder").show();
                $("#form_message").hide();
                //    $("#form_holder *").prop("disabled", false);
                // Reads the Json({ error = "..." }) error message sent back by your controller's BadRequest
                if (xhr.responseJSON && xhr.responseJSON.error) {
                    alert("Error: " + xhr.responseJSON.error);
                } else {
                    alert("An error occurred during processing.");
                }
            }
        });
    });

    window.renderNewItems = function (newItems, container) {
        const newCustomersList = document.getElementById('new-customers-list');
        const newProductsList = document.getElementById('new-products-list');
        const noItemsMessage = document.getElementById('no-items-message');
        const itemsDisplay = document.getElementById('items-display');

        // Clear previous content
        newCustomersList.innerHTML = '';
        newProductsList.innerHTML = '';
        noItemsMessage.style.display = 'none';
        itemsDisplay.style.display = 'none';

        container.style.display = 'block';
        console.log(newItems.newProducts);
        // Populate customers list
        if (newItems.newCustomers && newItems.newCustomers.length > 0) {
            newItems.newCustomers.forEach(customer => {
                const li = document.createElement('li');
                li.textContent = customer;
                li.style.marginBottom = '4px';
                newCustomersList.appendChild(li);
            });
        }

        // Populate products list
        if (newItems.newProducts && newItems.newProducts.length > 0) {
            newItems.newProducts.forEach(product => {
                const li = document.createElement('li');
                li.textContent = product;
                li.style.marginBottom = '4px';
                newProductsList.appendChild(li);
            });
        }

        // Show items display if there are any items
        if ((newItems.newCustomers && newItems.newCustomers.length > 0) ||
            (newItems.newProducts && newItems.newProducts.length > 0)) {
            itemsDisplay.style.display = 'block';
        } else {
            noItemsMessage.style.display = 'block';
        }
    };

});

function isValidImportForm() {

   
    if (!isNumeric($("#lcbo_fiscal_week").val())) {
        console.log("value my: ", $("#lcbo_fiscal_week").val());
        alert("Must be a number for fical week.")
        return false;
    }
    else if (!isNumeric($("#lcbo_fiscal_week").val() > 53)) {
        alert("Wrong LCBO fical week.")
        return false;
    }
    else {
        console.log("valid form");
    }

    return true;
}

function isNumeric(value) {
    return Number.isFinite(Number(value)) && value !== "";

}


$("#btn_get_lcbo_sales").on("click", function (e) {

 
    let startweek = $("#start_week").val();
    let endweek = $("#end_week").val();

    if (!isNumeric(startweek)) {
        alert("Please give a correct start week number");
        $("#start_week").focus();

        return;
    }
    if (!isNumeric(endweek)) {
        alert("Please give a correct end week number");
        $("#end_week").focus();

        return;
    }

    startweek = parseInt(startweek, 10) < 10 ? "0" + startweek : startweek;
    endweek = parseInt(endweek, 10) < 10 ? "0" + endweek : endweek;

    let startDate = $("#start_year").val() + startweek;
    let endDate = $("#end_year").val() + endweek;

 
    if (endDate <= startDate) {
        alert("Your End date is smaller than Start date.");
        return;
    }

  
    $.ajax({
        url: '/Reports/GetLCBOSalesByWeek',
        type: 'POST',
        data: {
            start_yearweek: startDate,
            end_yearWeek: endDate
        },
        xhrFields: {
            responseType: 'blob' // IMPORTANT for file download
        },
        success: function (data) {
            const blob = new Blob([data]);
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = 'LCBO_Sales.xlsx';
            a.click();
        }
    });

    // $.ajax({
    //     url: form.attr("action"),
    //     type: "POST",
    //     data: form.serialize(),
    //     success: function (data) {
    //         $('body').css('cursor', 'default');

    //         $("#form_holder").show();
    //         $("#form_message").hide();
    //         //    $("#form_holder *").prop("disabled", false);

    //         // Check if response contains newItems and that it's an array
    //         if (data && data.newItems) {

    //             //  alert("Data processed successfully!");

    //             // Example: Loop through the new items returned from the controller
    //             // Display new customers/products if present
    //             if (data.newItems) {
    //                 console.log('newItems:', data.newItems);
    //                 const newItems = data.newItems;
    //                 const newItemsContainer = document.getElementById('new-items-container');
    //                 const hasCustomers = newItems.newCustomers && newItems.newCustomers.length > 0;

    //                 console.log("hasCustomers", hasCustomers);
    //                 const hasProducts = newItems.newProducts && newItems.newProducts.length > 0;

    //                 if (hasCustomers || hasProducts) {
    //                     // Render items using Razor on the server
    //                     renderNewItems(newItems, newItemsContainer);
    //                     console.log("has c and p");
    //                 } else {
    //                     // Show "no items" message
    //                     newItemsContainer.style.display = 'block';
    //                     document.getElementById('no-items-message').style.display = 'block';
    //                     document.getElementById('items-display').style.display = 'none';

    //                     console.log("no new c and p");
    //                 }
    //             } else {
    //                 console.log('No newItems in data:');
    //             }

    //         } else {
    //             // Catches instances where response layout isn't what we expect
    //             alert("Processing failed or returned unexpected data format.");
    //             $('body').css('cursor', 'default');
    //             $("#form_holder").show();
    //             $("#form_message").hide();
    //             //    $("#form_holder *").prop("disabled", false);
    //         }
    //     },
    //     error: function (xhr, status, error) {
    //         $('body').css('cursor', 'default');
    //         $("#form_holder").show();
    //         $("#form_message").hide();
    //         //    $("#form_holder *").prop("disabled", false);
    //         // Reads the Json({ error = "..." }) error message sent back by your controller's BadRequest
    //         if (xhr.responseJSON && xhr.responseJSON.error) {
    //             alert("Error: " + xhr.responseJSON.error);
    //         } else {
    //             alert("An error occurred during processing.");
    //         }
    //     }
    // });
});



$("#btn_lcbo_products_distribution").on("click", function (e) {
    
    e.preventDefault();
    $('body').css('cursor', 'wait');
        $.ajax({
        url: '/Reports/GetLCBOInventory',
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
            console.log("date: ", $("#sp_importdate").text());
            const a = document.createElement('a');
            a.href = url;
            a.download = 'Ontario Product Distribution - ' + reportDate +   '.xlsx'; // file name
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



$('input[name="import_type"]').on('change', function () {
    if ($(this).is(':checked')) {
        console.log(this.value + '1111 is selected');

        console.log($('input[name="import_type"]:checked').val())

        let importType = this.value;

        if (importType == 2)// upload files
        {
            $(".upload-container").show();
            $('.fiscal_info *').prop('disabled', true);
            $("#frmLCBOFiscal").prop('disabled', true);
        }
        else {
            $(".upload-container").hide();
            $('.fiscal_info *').prop('disabled', false);
            $("#frmLCBOFiscal").prop('disabled', false);
        }
    }

});

