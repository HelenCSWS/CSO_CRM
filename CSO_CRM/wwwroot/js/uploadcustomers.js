$(function () {
    const dropZone = $('#drop-zone');
    const fileInput = $('#file-input');
    const uploadBtn = $('#upload-btn');
    const fileInfo = $('#file-info');
    const selectedFileName = $('#selected-file-name');
    const uploadResult = $('#upload-result');
    const progressContainer = $('#upload-progress');
    const progressBar = $('#upload-progress-bar');

    let selectedFile = null;

    dropZone.on('click', function () { fileInput.click(); });

    fileInput.on('change', function (e) {
        const f = e.target.files[0];
        if (f) handleFileSelection(f);
    });

    dropZone.on('dragenter dragover', function (e) { e.preventDefault(); dropZone.addClass('drag-over'); });
    dropZone.on('dragleave drop', function (e) { e.preventDefault(); dropZone.removeClass('drag-over'); });

    dropZone.on('drop', function (e) {
        e.preventDefault();
        const dt = e.originalEvent.dataTransfer;
        if (dt && dt.files && dt.files.length > 0) {
            handleFileSelection(dt.files[0]);
        }
    });

    function handleFileSelection(file) {
        selectedFile = file;
        selectedFileName.text(file.name);
        fileInfo.show();
        uploadBtn.prop('disabled', false);
    }

    function setBusy(isBusy) {
        document.body.style.cursor = isBusy ? 'wait' : 'default';
        uploadBtn.prop('disabled', isBusy);
        fileInput.prop('disabled', isBusy);
        if (isBusy) {
            dropZone.addClass('disabled');
            uploadResult.show().removeClass().addClass('upload-result info').text('Uploading file...');
        } else {
            dropZone.removeClass('disabled');
        }
    }

    uploadBtn.on('click', function () {
        if (!selectedFile) return;

        // UI: indicate busy
        setBusy(true);

        const formData = new FormData();
        formData.append('file', selectedFile);

        uploadResult.hide();
        progressBar.css('width', '0%');
        progressContainer.show();

        // Use raw XMLHttpRequest to avoid jQuery parsing issues when server returns binary
        (function () {
            var xhr = new XMLHttpRequest();
            xhr.open('POST', '/Uploads/UploadONCusotmers', true);
            xhr.responseType = 'blob';

            xhr.upload.onprogress = function (e) {
                if (e.lengthComputable) {
                    var percent = Math.round((e.loaded / e.total) * 100);
                    progressBar.css('width', percent + '%');
                }
            };

            xhr.onload = function () {
                progressContainer.hide();
                setBusy(false);

                var status = xhr.status;
                var contentType = xhr.getResponseHeader('Content-Type') || '';
                console.log('XHR onload', status, contentType);
                
                if (status >= 200 && status < 300) {
                    // If server returned binary file
                    if (contentType.indexOf('application/vnd.openxmlformats-officedocument.spreadsheetml.sheet') !== -1 || contentType.indexOf('application/octet-stream') !== -1) {
                        var blob = xhr.response;
                        var cd = xhr.getResponseHeader('Content-Disposition');
                        var fileName = 'New_Customers.xlsx';
                        if (cd) {
                            var m = cd.match(/filename\*=UTF-8''([^;\n\r]+)/i) || cd.match(/filename="?([^";]+)"?/i);
                            if (m && m[1]) fileName = decodeURIComponent(m[1]);
                        }
                        var url = window.URL.createObjectURL(blob);
                        var a = document.createElement('a');
                        a.href = url;
                        a.download = fileName;
                        document.body.appendChild(a);
                        a.click();
                        a.remove();
                        window.URL.revokeObjectURL(url);

                        uploadResult.show().removeClass().addClass('upload-result success').html('<strong>Upload finished - download started</strong>');
                        dropZone.hide();
                        fileInput.hide();
                        uploadBtn.hide();
                        fileInfo.hide();
                    } else {
                        // assume JSON text in response blob
                        var reader = new FileReader();
                        reader.onload = function () {
                            try {
                                var json = JSON.parse(reader.result);
                                if (json && json.success) {
                                    if (json.message && json.message.toLowerCase().includes('no new customer')) {
                                        uploadResult.show().removeClass().addClass('upload-result info').html('<strong>' + json.message + '</strong>');
                                        setBusy(false);
                                    } else {
                                        uploadResult.show().removeClass().addClass('upload-result success').html('<strong>' + (json.message || 'Upload finished') + '</strong>');
                                        dropZone.hide();
                                        fileInput.hide();
                                        uploadBtn.hide();
                                        fileInfo.hide();
                                    }
                                } else {
                                    uploadResult.show().removeClass().addClass('upload-result error').text((json && json.message) || 'Upload failed');
                                    setBusy(false);
                                }
                            } catch (e) {
                                uploadResult.show().removeClass().addClass('upload-result error').text('Unexpected server response');
                                console.error('Error parsing JSON blob', e, reader.result);
                                setBusy(false);
                            }
                        };
                        reader.onerror = function () {
                            uploadResult.show().removeClass().addClass('upload-result error').text('Error reading server response');
                            setBusy(false);
                        };
                        reader.readAsText(xhr.response);
                    }
                } else {
                    // non-2xx - try to read JSON error from blob
                    var readerErr = new FileReader();
                    readerErr.onload = function () {
                        try {
                            var json = JSON.parse(readerErr.result);
                            uploadResult.show().removeClass().addClass('upload-result error').text(json && json.message ? json.message : ('Upload failed: ' + status));
                        } catch (e) {
                            uploadResult.show().removeClass().addClass('upload-result error').text('Server error during upload: ' + status + ' ' + (xhr.statusText || ''));
                            console.error('Error response text:', readerErr.result);
                        }
                    };
                    readerErr.onerror = function () {
                        uploadResult.show().removeClass().addClass('upload-result error').text('Server error during upload: ' + status);
                    };
                    readerErr.readAsText(xhr.response);
                }
            };

            xhr.onerror = function () {
                progressContainer.hide();
                setBusy(false);
                uploadResult.show().removeClass().addClass('upload-result error').text('Network error during upload');
            };

            xhr.send(formData);
        })();
    });
});
