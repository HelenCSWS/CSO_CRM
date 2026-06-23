document.addEventListener("DOMContentLoaded", function () {

    const dropZone = document.getElementById("drop-zone");
    const fileInput = document.getElementById("file-input");
    const uploadBtn = document.getElementById("upload-btn");
    const fileInfo = document.getElementById("file-info");
    const selectedFilesList = document.getElementById("selected-files-list");
    const uploadResult = document.getElementById("upload-result");
    const progressContainer = document.getElementById("upload-progress");
    const progressBar = document.getElementById("upload-progress-bar");
    const rowsContainer = document.getElementById("rows-container");
    const rowsTableBody = document.querySelector("#rows-table tbody");

    const MAX_FILES = 5;
    let selectedFiles = [];

    // Trigger file selection window when clicking the drop zone box
    dropZone.addEventListener("click", function () {
        fileInput.click();
    });

    // Handle manual file selection change
    fileInput.addEventListener("change", function (e) {
        handleFileSelection(e.target.files);
    });

    // Handle drag and drop visual highlights
    ["dragenter", "dragover"].forEach(eventName => {
        dropZone.addEventListener(eventName, function (e) {
            e.preventDefault();
            dropZone.classList.add("drag-over");
        }, false);
    });

    ["dragleave", "drop"].forEach(eventName => {
        dropZone.addEventListener(eventName, function (e) {
            e.preventDefault();
            dropZone.classList.remove("drag-over");
        }, false);
    });

    // Handle files dropped inside the box
    dropZone.addEventListener("drop", function (e) {
        const dt = e.dataTransfer;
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
            uploadResult.style.display = 'block';
            uploadResult.className = 'upload-result error';
            uploadResult.innerHTML = `<strong>Error:</strong> Maximum ${MAX_FILES} files allowed. Only the first ${MAX_FILES} files will be uploaded.`;
        } else {
            uploadResult.style.display = 'none';
        }

        // Update file list display
        selectedFilesList.innerHTML = '';
        selectedFiles.forEach(file => {
            const li = document.createElement('li');
            li.textContent = `${file.name} (${(file.size / 1024).toFixed(2)} KB)`;
            selectedFilesList.appendChild(li);
        });

        fileInfo.style.display = "block";
        uploadBtn.disabled = false;
    }

    function setBusy(isBusy) {
        document.body.style.cursor = isBusy ? 'wait' : 'default';
        if (isBusy) {
            // hide interactive controls while uploading
            dropZone.style.display = 'none';
            fileInfo.style.display = 'none';
            uploadBtn.disabled = true;
        } else {
            dropZone.style.display = '';
            fileInfo.style.display = selectedFiles.length > 0 ? 'block' : 'none';
            uploadBtn.disabled = selectedFiles.length === 0;
        }
    }

    uploadBtn.addEventListener("click", function () {

        var report_type = this.getAttribute("data-report-type");

        if (selectedFiles.length === 0) return;

        const formData = new FormData();

        if (report_type === "51") {
            // Append all selected files
            selectedFiles.forEach((file, index) => {

                formData.append("files", file);
            });
        }
        else if (report_type === "52") {
            formData.append("file", selectedFiles[0]);                
        }

        // prepare UI
        uploadResult.style.display = 'none';
        if (rowsContainer) rowsContainer.style.display = 'none';
        if (rowsTableBody) rowsTableBody.innerHTML = '';
        progressBar.style.width = '0%';
        progressContainer.style.display = 'block';
        setBusy(true);

        let controllerlink = '/Uploads/UploadONSales'; // 51

        if (report_type == 52)
            controllerlink = '/Uploads/UploadLDBOInventory'; // 52

        const xhr = new XMLHttpRequest();
        xhr.open('POST',controllerlink , true);
        xhr.responseType = 'json';

        xhr.upload.onprogress = function (e) {
            if (e.lengthComputable) {
                const percent = Math.round((e.loaded / e.total) * 100);
                progressBar.style.width = percent + '%';
            } else {
                // Indeterminate progress - animate or set to 50%
                progressBar.style.width = '50%';
            }
        };

        xhr.onload = function () {
            progressContainer.style.display = 'none';
            setBusy(false);

            if (xhr.status >= 200 && xhr.status < 300) {
                const data = xhr.response;
                if (!data) {
                    uploadResult.style.display = 'block';
                    uploadResult.className = 'upload-result error';
                    uploadResult.innerHTML = '<strong>Error:</strong> invalid server response';
                    return;
                }

                // If server returned a BadRequest JSON error, show it
                if (data.error) {
                    uploadResult.style.display = 'block';
                    uploadResult.className = 'upload-result error';
                    uploadResult.innerHTML = `<strong>Error:</strong> ${data.error}`;
                    return;
                }

                // Handle success message when upload succeeds but no new items
                if (data.success && data.message) {
                    uploadResult.style.display = 'block';
                    uploadResult.className = 'upload-result success';
                    uploadResult.innerHTML = `<strong>${data.message}</strong>`;

                    // Clear the file selection control and reset UI
                    selectedFiles = [];
                    fileInput.value = '';
                    fileInfo.style.display = 'none';
                    selectedFilesList.innerHTML = '';

                    // Show upload controls again so user can select another file
                    dropZone.style.display = '';
                    uploadBtn.disabled = true;

                    return;
                }

                if (report_type == 51) {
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
                        console.log('No newItems in data:', data);
                    }
                }
                // Excel generation commented out on server; do not attempt to download
                /*
                // Trigger download if excelBase64 provided
                if (data.excelBase64) {
                    try {
                        const byteCharacters = atob(data.excelBase64);
                        const byteNumbers = new Array(byteCharacters.length);
                        for (let i = 0; i < byteCharacters.length; i++) {
                            byteNumbers[i] = byteCharacters.charCodeAt(i);
                        }
                        const byteArray = new Uint8Array(byteNumbers);
                        const blob = new Blob([byteArray], { type: data.excelContentType || 'application/octet-stream' });
                        const url = window.URL.createObjectURL(blob);
                        const a = document.createElement('a');
                        a.href = url;
                        a.download = data.excelFileName || 'SalesData.xlsx';
                        document.body.appendChild(a);
                        a.click();
                        a.remove();
                        window.URL.revokeObjectURL(url);
                    } catch (ex) {
                        console.error('Download error', ex);
                    }
                }
                */

                uploadResult.style.display = 'block';
                uploadResult.className = 'upload-result success';
                uploadResult.innerHTML = '<strong>Upload processed.</strong>';

                // Hide upload controls on success
                try {
                    dropZone.style.display = 'none';
                    fileInput.style.display = 'none';
                    uploadBtn.style.display = 'none';
                    fileInfo.style.display = 'none';
                } catch (e) {
                    // ignore if elements not present
                }

            } else {
                uploadResult.style.display = 'block';
                uploadResult.className = 'upload-result error';
                let message = 'Server returned status ' + xhr.status;
                try { if (xhr.response && xhr.response.error) message = xhr.response.error; } catch (e) {}
                uploadResult.innerHTML = `<strong>Error:</strong> ${message}`;
            }

            // reset selection so user can upload another file if desired
        };
        xhr.onerror = function () {
            progressContainer.style.display = 'none';
            setBusy(false);
            uploadResult.style.display = 'block';
            uploadResult.className = 'upload-result error';
            uploadResult.innerHTML = '<strong>Error:</strong> Network or server error during upload.';
        };
        xhr.send(formData);
    });

  
        // Render new items (customers and products) in the container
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

