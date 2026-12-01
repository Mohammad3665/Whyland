document.addEventListener('DOMContentLoaded', function () {
    /* ---- Print invoice ----
       The page itself is not what gets printed: its header, breadcrumbs, sidebar, buttons and
       footer would all land on the paper. The button fetches the same PDF the download link
       serves and prints that document, so the paper carries the invoice and nothing else. */
    var printBtn = document.getElementById('print-invoice');

    if (!printBtn) {
        return;
    }

    var pdfUrl = printBtn.dataset.pdfUrl || '';

    if (!pdfUrl) {
        return;
    }

    var FRAME_ID = 'invoice-print-frame';
    var PRINT_DELAY_MS = 300;
    var FRAME_LIFETIME_MS = 120000;

    function printFrame(frame, objectUrl) {
        if (frame.dataset.printed === 'true') {
            return;
        }

        frame.dataset.printed = 'true';

        try {
            frame.contentWindow.focus();
            frame.contentWindow.print();
        } catch (error) {
            // A browser that refuses to print an embedded document still gets the file.
            window.open(objectUrl, '_blank');
        }
    }

    printBtn.addEventListener('click', function () {
        printBtn.disabled = true;

        fetch(pdfUrl, { credentials: 'same-origin' })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('invoice pdf ' + response.status);
                }

                return response.blob();
            })
            .then(function (blob) {
                var objectUrl = URL.createObjectURL(blob);
                var previous = document.getElementById(FRAME_ID);

                if (previous) {
                    previous.remove();
                }

                var frame = document.createElement('iframe');
                frame.id = FRAME_ID;
                frame.title = 'فاکتور آماده چاپ';
                frame.setAttribute('aria-hidden', 'true');

                /* A zero-sized frame prints as a blank sheet (or as the page behind it), so the
                   frame keeps a real A4 page size and is parked outside the viewport instead. */
                frame.style.position = 'fixed';
                frame.style.top = '0';
                frame.style.left = '-10000px';
                frame.style.width = '816px';
                frame.style.height = '1056px';
                frame.style.border = '0';
                frame.src = objectUrl;

                var print = function () {
                    printFrame(frame, objectUrl);
                };

                frame.addEventListener('load', function () {
                    // The PDF viewer needs a moment after load before it can be printed.
                    window.setTimeout(print, PRINT_DELAY_MS);
                });

                // Some viewers never fire load for a PDF frame; printing late still beats nothing.
                window.setTimeout(print, 1500);

                document.body.appendChild(frame);

                // The frame and its blob stay alive while the print dialog may still be reading
                // them; removing the frame any earlier can empty the paper.
                window.setTimeout(function () {
                    frame.remove();
                    URL.revokeObjectURL(objectUrl);
                }, FRAME_LIFETIME_MS);
            })
            .catch(function () {
                // The download endpoint itself is the fallback: the browser shows the PDF inline
                // and its own print command is then one click away.
                window.open(pdfUrl, '_blank');
            })
            .finally(function () {
                printBtn.disabled = false;
            });
    });
});
