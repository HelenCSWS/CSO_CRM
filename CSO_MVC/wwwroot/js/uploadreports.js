$(function () {

    const MAX_FILES = 5;
    let selectedFiles = [];

    // Trigger file selection window when clicking the drop zone box
    $("#drop-zone").on("click", function () {
        $("#file-input").trigger("click");
    });

    // Handle manual file selection change
    $("#file-input").on("change", function (e) {
        handleFileSelection(e.target.files);
    });

    // Handle drag and drop visual highlights
    $("#drop-zone").on("dragenter dragover", function (e) {
        e.preventDefault();
        $("#drop-zone").addClass("drag-over");
    });

    $("#drop-zone").on("dragleave drop", function (e) {
        e.preventDefault();
        $("#drop-zone").removeClass("drag-over");
    });

    // Handle files dropped inside the box
    $("#drop-zone").on("drop", function (e) {
        const dt = e.originalEvent.dataTransfer;
        const files = dt.files;
        if (files.length > 0) {
            handleFileSelection(files);
        }
    });

    // Register file selection internally and update UI text
    function handleFileSelection(filesCollection) {
        if (!filesCollection || filesCollection.length === 0) return;

        // Convert FileList to array and enforce max 5 files
        selectedFiles = Array.from(filesCollection).slice(0, MAX_FILES);

        if (filesCollection.length > MAX_FILES) {
            $("#upload-result")
                .show()
                .attr("class", "upload-result error")
                .html(`<strong>Error:</strong> Maximum ${MAX_FILES} files allowed. Only the first ${MAX_FILES} files will be uploaded.`);
        } else {
            $("#upload-result").hide();
        }

        // Update file list display
        $("#selected-files-list").empty();
        selectedFiles.forEach(file => {
            $("#selected-files-list").append(
                $("<li>").text(`${file.name} (${(file.size / 1024).toFixed(2)} KB)`)
            );
        });

        $("#file-info").show();
        $("#upload-btn").prop("disabled", false);
    }

    function setBusy(isBusy) {
        $("body").css("cursor", isBusy ? "wait" : "default");
        if (isBusy) {
            // hide interactive controls while uploading
            $("#drop-zone").hide();
            $("#file-info").hide();
            $("#upload-btn").prop("disabled", true);
        } else {
            $("#drop-zone").show();
            $("#file-info").toggle(selectedFiles.length > 0);
            $("#upload-btn").prop("disabled", selectedFiles.length === 0);
        }
    }

    $("#upload-btn").on("click", function () {

       const report_type = $(this).data("report-type");

        if (selectedFiles.length === 0) return;

        const formData = new FormData();

        if (report_type == 51) {
            // Append all selected files
            selectedFiles.forEach(file => {
                formData.append("files", file);
            });
        }
        else if (report_type == 52) { // lcbo products distribution
            formData.append("file", selectedFiles[0]);
        }
        else if (report_type == 32) { // mb products distribution
            formData.append("file", selectedFiles[0]);
        }
        else if (report_type == 33) { // mb items
            formData.append("file", selectedFiles[0]);
        }

        // prepare UI
        $("#upload-result").hide();
        if ($("#rows-container").length) $("#rows-container").hide();
        if ($("#rows-table tbody").length) $("#rows-table tbody").empty();
        $("#upload-progress-bar").css("width", "0%");
        $("#upload-progress").show();
        setBusy(true);

        let controllerlink = '/Uploads/UploadONSales'; // 51

        if (report_type == 52)
            controllerlink = '/Uploads/UploadLDBOInventory'; // 52

        if (report_type == 32) // MB inventory
            controllerlink = '/Uploads/UploadMBLInventory'; // 32

        if (report_type == 33) // MB items
            controllerlink = '/Uploads/UploadMBItems'; // 33

        $.ajax({
            url: controllerlink,
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            dataType: 'json',
            xhr: function () {
                const xhr = new window.XMLHttpRequest();
                xhr.upload.addEventListener("progress", function (e) {
                    if (e.lengthComputable) {
                        const percent = Math.round((e.loaded / e.total) * 100);
                        $("#upload-progress-bar").css("width", percent + "%");
                    } else {
                        // Indeterminate progress - animate or set to 50%
                        $("#upload-progress-bar").css("width", "50%");
                    }
                }, false);
                return xhr;
            },
            success: function (data) {
                $("#upload-progress").hide();
                setBusy(false);

                if (!data) {
                    $("#upload-result")
                        .show()
                        .attr("class", "upload-result error")
                        .html('<strong>Error:</strong> invalid server response');
                    return;
                }

                // If server returned a BadRequest JSON error, show it
                if (data.error) {
                    $("#upload-result")
                        .show()
                        .attr("class", "upload-result error")
                        .html(`<strong>Error:</strong> ${data.error}`);
                    return;
                }

                // Handle success message when upload succeeds but no new items
                if (data.success && data.message) {
                    $("#upload-result")
                        .show()
                        .attr("class", "upload-result success")
                        .html(`<strong>${data.message}</strong>`);

                    // Clear the file selection control and reset UI
                    selectedFiles = [];
                    $("#file-input").val('');
                    $("#file-info").hide();
                    $("#selected-files-list").empty();

                    // Show upload controls again so user can select another file
                    $("#drop-zone").show();
                    $("#upload-btn").prop("disabled", true);

                    return;
                }

                if (report_type == 51) {
                    // Display new customers/products if present
                    if (data.newItems) {
                        console.log('newItems:', data.newItems);
                        const newItems = data.newItems;
                        const hasCustomers = newItems.newCustomers && newItems.newCustomers.length > 0;

                        console.log("hasCustomers", hasCustomers);
                        const hasProducts = newItems.newProducts && newItems.newProducts.length > 0;

                        if (hasCustomers || hasProducts) {
                            // Render items using Razor on the server
                            renderNewItems(newItems, $("#new-items-container"));
                            console.log("has c and p");
                        } else {
                            // Show "no items" message
                            $("#new-items-container").show();
                            $("#no-items-message").show();
                            $("#items-display").hide();

                            console.log("no new c and p");
                        }
                    } else {
                        console.log('No newItems in data:', data);
                    }
                }

                $("#upload-result")
                    .show()
                    .attr("class", "upload-result success")
                    .html('<strong>Upload processed.</strong>');

                $("#sp_importdate").text(data["import_date"]);

                // Hide upload controls on success
                $("#drop-zone").hide();
                $("#file-input").hide();
                $("#upload-btn").hide();
                $("#file-info").hide();

                $("#btn_lcbo_products_distribution").show();
            },
            error: function (xhr) {
                $("#upload-progress").hide();
                setBusy(false);
                $("#upload-result").show().attr("class", "upload-result error");

                let message = 'Server returned status ' + xhr.status;
                try {
                    if (xhr.responseJSON && xhr.responseJSON.error) {
                        message = xhr.responseJSON.error;
                    }
                } catch (e) { }

                $("#upload-result").html(`<strong>Error:</strong> ${message}`);
                $("#btn_lcbo_products_distribution").show();
            }
        });
    });

    // Render new items (customers and products) in the container
    window.renderNewItems = function (newItems, $container) {

        // Clear previous content
        $("#new-customers-list").empty();
        $("#new-products-list").empty();
        $("#no-items-message").hide();
        $("#items-display").hide();

        $container.show();

        // Populate customers list
        if (newItems.newCustomers && newItems.newCustomers.length > 0) {
            newItems.newCustomers.forEach(customer => {
                $("#new-customers-list").append($("<li>").text(customer).css("margin-bottom", "4px"));
            });
        }

        // Populate products list
        if (newItems.newProducts && newItems.newProducts.length > 0) {
            newItems.newProducts.forEach(product => {
                $("#new-products-list").append($("<li>").text(product).css("margin-bottom", "4px"));
            });
        }

        // Show items display if there are any items
        if ((newItems.newCustomers && newItems.newCustomers.length > 0) ||
            (newItems.newProducts && newItems.newProducts.length > 0)) {
            $("#items-display").show();
        } else {
            $("#no-items-message").show();
        }
    };

});
