document.addEventListener("DOMContentLoaded", function () {

    const dropZone = document.getElementById("drop-zone");
    const fileInput = document.getElementById("file-input");
    const uploadBtn = document.getElementById("upload-btn");
    const fileInfo = document.getElementById("file-info");
    const selectedFileName = document.getElementById("selected-file-name");
    const uploadResult = document.getElementById("upload-result");

    let selectedFile = null;

    // Trigger file selection window when clicking the drop zone box
    dropZone.addEventListener("click", function () {
        fileInput.click();
    });

    // Handle manual file selection change
    fileInput.addEventListener("change", function (e) {
        handleFileSelection(e.target.files[0]);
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
            handleFileSelection(files[0]);
        }
    });

    // Register file selection internally and update UI text
    function handleFileSelection(file) {
        if (!file) return;
        selectedFile = file;
        selectedFileName.textContent = `${file.name} (${(file.size / 1024).toFixed(2)} KB)`;
        fileInfo.style.display = "block";
        uploadBtn.disabled = false;
    }

    // Handle async upload action via Fetch API
    // uploadBtn.addEventListener("click", function () {

    //     if (!selectedFile) return;

    //     const formData = new FormData();
    //     formData.append("file", selectedFile);

    //     // Reset display states before starting transmission
    //     uploadResult.style.display = "none";
    //     uploadResult.className = "upload-result";
    //     uploadBtn.disabled = true;
    //     uploadBtn.textContent = "Uploading...";

    //     fetch("/Uploads/UploadFile", {
    //         method: "POST",
    //         body: formData
    //     })
    //         .then(response => {
    //             if (!response.ok) throw new Error("Upload failed on the server.");
    //             return response.json();
    //         })
    //         .then(data => {
    //             uploadResult.className = "upload-result success";
    //             uploadResult.innerHTML = `<strong>Success!</strong><br/> Name: ${data.fileName}<br/> Size: ${data.fileSize}`;
    //             uploadResult.style.display = "block";
    //         })
    //         .catch(error => {
    //             uploadResult.className = "upload-result error";
    //             uploadResult.innerHTML = `<strong>Error:</strong> ${error.message}`;
    //             uploadResult.style.display = "block";
    //         })
    //         .finally(() => {
    //             uploadBtn.disabled = false;
    //             uploadBtn.textContent = "Upload File";
    //         });
    // });

    uploadBtn.addEventListener("click", function () {
        if (!selectedFile) return;

        const formData = new FormData();
        formData.append("file", selectedFile);

        // Update URL to the new export method
        fetch("/Uploads/ExportDatToExcel", {
            method: "POST",
            body: formData
        })
            .then(response => {
                if (!response.ok) throw new Error("Processing failed.");
                return response.blob(); // Get the response as a blob (file)
            })
            .then(blob => {
                // Create a temporary link to trigger download
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = "SalesData.xlsx";
                document.body.appendChild(a);
                a.click();
                a.remove();
            })
            .catch(error => {
                console.error(error);
                alert("Error exporting file.");
            });
    });
});