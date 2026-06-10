$(document).ready(function () {
    $("#form_message").hide();

    $("#import_lcbo_sales_org").on("click", function (e) {
 
        e.preventDefault(); // Prevents default form behavior

        var form = $("#frmLCBOFiscal");

        $.ajax({
            url: form.attr("action"), // Grabs "/Home/SubmitData" automatically
            type: "POST",
            data: form.serialize(), // Converts form fields into data payload
            success: function (response) {
                if (response.success) {
                    alert("Data saved successfully: " + response.message);
                } else {
                    alert("Error: " + response.message);
                }
            },
            error: function () {
                alert("An error occurred during processing.");
            }
        });
    });

    $("#import_lcbo_sales_v1").on("click", function (e) {
        alert("Button was clicked!");

        e.preventDefault(); // Prevents default form behavior

        var form = $("#frmLCBOFiscal");

        $.ajax({
            url: form.attr("action"),
            type: "POST",
            data: form.serialize(),
            success: function (response) {
                // Check if response contains newItems and that it's an array
                if (response && response.newItems) {

                    alert("Data processed successfully!");
                 //   console.log("All new items:", response.newItems);

                    console.log("All new items length:", response.newItems.length);

                    item = response.newItems;
                    // Example: Loop through the new items returned from the controller
                    if (response.newItems.length > 0) {
                        // $.each(response.newItems, function (index, item) {
                        //     // Assuming your item object has properties like 'SKU' or 'product_name'
                        //     console.log("Item " + index + ": ", item);


                        // });

                        alert("new items were found!");
                    }
                    else {
                        alert("No new items were found/imported.");
                    }

                } else {
                    // Catches instances where response layout isn't what we expect
                    alert("Processing failed or returned unexpected data format.");
                }
            },
            error: function (xhr, status, error) {
                // Reads the Json({ error = "..." }) error message sent back by your controller's BadRequest
                if (xhr.responseJSON && xhr.responseJSON.error) {
                    alert("Error: " + xhr.responseJSON.error);
                } else {
                    alert("An error occurred during processing.");
                }
            }
        });
    });

    $("#import_lcbo_sales").on("click", function (e) {

        $('body').css('cursor', 'progress');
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
            //    $("#form_holder *").prop("disabled", false);
                
                // Check if response contains newItems and that it's an array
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
                    alert("Processing failed or returned unexpected data format.");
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

    //     $.ajax({
    //         type: "POST",
    //         // Best practice: Use the URL helper to prevent broken paths
    //         url: '@Url.Action("SubmitData", "Home")',
    //         data: userData,
    //         success: function (response) {
    //             if (response.success) {
    //                 $("#resultMessage").html("<span style='color:green;'>" + response.message + "</span>");
    //             } else {
    //                 $("#resultMessage").html("<span style='color:red;'>Failed to process data.</span>");
    //             }
    //         },
    //         error: function (xhr, status, error) {
    //             console.error("AJAX Error: ", error);
    //             alert("An error occurred while processing your request.");
    //         }
    //     });
    // });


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
                newProducts.appendChild(li);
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