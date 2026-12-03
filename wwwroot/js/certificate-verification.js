(() => {
    const startButton = document.getElementById("start-qr-scan");
    const stopButton = document.getElementById("stop-qr-scan");
    const video = document.getElementById("qr-scanner-video");
    const container = document.getElementById("qr-scanner-container");
    const status = document.getElementById("qr-scan-status");
    const numberInput = document.getElementById("certificate-number");

    if (!startButton || !stopButton || !video || !container || !status || !numberInput) {
        return;
    }

    let stream;
    let scanTimer;

    const stopScanning = () => {
        window.clearInterval(scanTimer);
        stream?.getTracks().forEach(track => track.stop());
        stream = undefined;
        video.srcObject = null;
        container.hidden = true;
    };

    stopButton.addEventListener("click", () => {
        stopScanning();
        status.textContent = "Camera scanning stopped.";
    });

    startButton.addEventListener("click", async () => {
        if (!("BarcodeDetector" in window) || !navigator.mediaDevices?.getUserMedia) {
            status.textContent = "Camera QR scanning is not supported in this browser. Enter the certificate number manually.";
            return;
        }

        try {
            const detector = new BarcodeDetector({ formats: ["qr_code"] });
            stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "environment" } });
            video.srcObject = stream;
            container.hidden = false;
            await video.play();
            status.textContent = "Point the camera at the certificate QR code.";
            scanTimer = window.setInterval(async () => {
                if (video.readyState < HTMLMediaElement.HAVE_CURRENT_DATA) {
                    return;
                }

                try {
                    const codes = await detector.detect(video);
                    if (!codes.length) {
                        return;
                    }

                    const scannedUrl = new URL(codes[0].rawValue);
                    if (scannedUrl.origin !== window.location.origin
                        || !scannedUrl.pathname.endsWith("/Certificates/Verify")) {
                        status.textContent = "This QR code is not a Janma Sewa demo verification link.";
                        return;
                    }

                    const certificateNumber = scannedUrl.searchParams.get("certificateNumber");
                    if (!certificateNumber) {
                        status.textContent = "The QR code does not contain a certificate number.";
                        return;
                    }

                    stopScanning();
                    numberInput.value = certificateNumber;
                    numberInput.form.requestSubmit();
                } catch {
                    status.textContent = "The QR code could not be read. Keep it in view or enter the certificate number manually.";
                }
            }, 400);
        } catch {
            stopScanning();
            status.textContent = "The camera could not be opened. Check browser permission or enter the certificate number manually.";
        }
    });

    window.addEventListener("pagehide", stopScanning);
})();
