window.setAgentFormIdentity = function(name, company) {
    if (name) {
        $("#bid-agent-name").val(name);
        const el = document.getElementById("bid-agent-name");
        if (el) el.value = name;
    }
    if (company) $("#bid-company").val(company);
};

window.initAgent = function() {
    "use strict";

    let activeRequests = [];
    let selectedRequest = null;

    // ==========================================
    // Fetch Requests from DB API
    // ==========================================
    async function loadRequests() {
        const $tableBody = $("#requestsTableBody");
        $tableBody.html(`
            <tr>
                <td colspan="5" class="text-center py-5 text-muted">
                    <span class="spinner-border spinner-border-sm me-2" role="status"></span>
                    טוען בקשות ביטוח ממאגר PostgreSQL...
                </td>
            </tr>
        `);

        try {
            const res = await fetch("/api/agent/requests");
            if (!res.ok) throw new Error(`שגיאת שרת: ${res.status}`);

            activeRequests = await res.json();
            renderRequestsTable();

        } catch (err) {
            $tableBody.html(`
                <tr>
                    <td colspan="5" class="text-center py-5 text-danger fw-bold">
                        ❌ שגיאה בטעינת הבקשות: ${err.message}
                    </td>
                </tr>
            `);
        }
    }

    // ==========================================
    // Render Table rows
    // ==========================================
    function renderRequestsTable() {
        const $tableBody = $("#requestsTableBody");
        $tableBody.empty();

        if (activeRequests.length === 0) {
            $tableBody.html(`
                <tr>
                    <td colspan="5" class="text-center py-5 text-muted">
                        אין בקשות ביטוח פעילות במערכת כרגע.
                    </td>
                </tr>
            `);
            return;
        }

        activeRequests.forEach(req => {
            const dateStr = new Date(req.createdAt).toLocaleDateString("he-IL", {
                month: "short",
                day: "numeric",
                hour: "2-digit",
                minute: "2-digit"
            });

            const row = `
                <tr class="request-row" data-id="${req.id}" style="cursor:pointer;">
                    <td class="ps-4 text-muted">${dateStr}</td>
                    <td><strong>${req.carManufacturer} ${req.carModel || ''}</strong> <div class="small text-muted">${req.carPlateNumber}</div></td>
                    <td>${req.driverFullName}</td>
                    <td><span class="badge bg-light text-dark border">${req.coverageType}</span></td>
                    <td class="pe-4 text-center">
                        <button class="btn btn-sm btn-outline-primary px-3">הצג פנייה</button>
                    </td>
                </tr>
            `;
            $tableBody.append(row);
        });

        // Click handler on rows
        $(".request-row").click(function() {
            const reqId = parseInt($(this).attr("data-id"));
            selectRequest(reqId);
        });
    }

    // ==========================================
    // Load Details panel
    // ==========================================
    function selectRequest(reqId) {
        selectedRequest = activeRequests.find(r => r.id === reqId);
        if (!selectedRequest) return;

        // Reset previous form errors
        $("#bidSubmissionForm")[0].reset();

        // Highlight selected row
        $(".request-row").removeClass("table-active");
        $(`.request-row[data-id="${reqId}"]`).addClass("table-active");

        // Fill Details Panel
        $("#det-coverage").text(selectedRequest.coverageType);
        $("#det-plate").text(selectedRequest.carPlateNumber);
        $("#det-year").text(selectedRequest.carYear || "לא ידוע");
        $("#det-make").text(selectedRequest.carManufacturer);
        $("#det-model").text(selectedRequest.carModel || "לא ידוע");
        $("#det-type").text(selectedRequest.carType || "נוסעים");

        $("#det-driver-name").text(selectedRequest.driverFullName);
        $("#det-driver-phone").text(selectedRequest.driverPhone);
        $("#det-driver-age").text(selectedRequest.driverAge || "לא ידוע");
        $("#det-driver-license").text(selectedRequest.licenseYears || "לא ידוע");

        const isContinuous = selectedRequest.continuousInsuranceLast3Years === true ? "כן (רצוף)" : (selectedRequest.continuousInsuranceLast3Years === false ? "לא" : "לא צוין");
        const hasClaimsStr = selectedRequest.hasClaimsLast3Years === true ? "כן" : (selectedRequest.hasClaimsLast3Years === false ? "ללא תביעות" : "ללא תביעות");
        
        $("#det-continuous-insurance").text(isContinuous);
        $("#det-has-claims").text(hasClaimsStr);
        $("#det-revocations").text(selectedRequest.licenseRevocationsLast3Years || "0");
        $("#det-injury-accidents").text(selectedRequest.bodilyInjuryAccidentsLast3Years || "0");
        
        if (selectedRequest.notes) {
            $("#det-notes-wrapper").show();
            $("#det-notes").text(selectedRequest.notes);
        } else {
            $("#det-notes-wrapper").hide();
        }

        // Addons rendering
        const $addonsContainer = $("#det-addons-container");
        $addonsContainer.empty();
        
        let hasAddons = false;
        if (selectedRequest.glassCoverage) {
            $addonsContainer.append('<span class="badge bg-success-subtle text-success border border-success-subtle px-2.5 py-1.5 rounded-pill">🔮 שמשות</span>');
            hasAddons = true;
        }
        if (selectedRequest.roadsideAssistance) {
            $addonsContainer.append('<span class="badge bg-success-subtle text-success border border-success-subtle px-2.5 py-1.5 rounded-pill">🛠️ גרירה</span>');
            hasAddons = true;
        }
        if (selectedRequest.replacementCar) {
            $addonsContainer.append('<span class="badge bg-success-subtle text-success border border-success-subtle px-2.5 py-1.5 rounded-pill">🚗 רכב חלופי</span>');
            hasAddons = true;
        }

        if (!hasAddons) {
            $addonsContainer.html('<span class="text-muted small">ללא הרחבות נוספות</span>');
        }

        // Set request ID to the hidden input
        $("#bid-request-id").val(selectedRequest.id);

        // Switch panels visibility
        $("#noSelectionPlaceholder").addClass("d-none");
        $("#detailsPanel").removeClass("d-none");

        // Scroll detail panel on mobile
        if ($(window).width() < 992) {
            document.getElementById("detailsPanel").scrollIntoView({ behavior: "smooth" });
        }
    }

    // ==========================================
    // Submit Bid
    // ==========================================
    $("#bidSubmissionForm").submit(async function(e) {
        e.preventDefault();
        
        const requestId = parseInt($("#bid-request-id").val());
        const companyName = $("#bid-company").val();
        const agentName = $("#bid-agent-name").val().trim();
        
        const compVal = parseFloat($("#bid-comprehensive-premium").val());
        const mandVal = parseFloat($("#bid-mandatory-premium").val());
        const comprehensivePremium = isNaN(compVal) ? 0 : compVal;
        const mandatoryPremium = isNaN(mandVal) ? 0 : mandVal;
        const annualPremium = comprehensivePremium + mandatoryPremium;
        
        const deductible = parseFloat($("#bid-deductible").val());
        const summary = $("#bid-summary").val().trim();

        if (!requestId || !companyName || !agentName || isNaN(deductible) || annualPremium <= 0) {
            alert("נא למלא את שדות החובה ולציין לפחות מחיר מקיף/צד ג' או חובה.");
            return;
        }

        const payload = {
            requestId: requestId,
            companyName: companyName,
            agentName: agentName,
            comprehensivePremium: comprehensivePremium,
            mandatoryPremium: mandatoryPremium,
            annualPremium: annualPremium,
            deductible: deductible,
            policySummary: summary || null
        };

        const $btn = $("#submitBidBtn");
        const $spinner = $("#bidSpinner");
        
        $btn.prop("disabled", true);
        $spinner.removeClass("d-none");

        try {
            const res = await fetch("/api/agent/bid", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });

            if (!res.ok) {
                const txt = await res.text();
                throw new Error(txt || `שגיאת שרת: ${res.status}`);
            }

            // Show Bootstrap Success Toast
            const toastEl = document.getElementById("successToast");
            const toast = new bootstrap.Toast(toastEl);
            toast.show();

            // Reset panel state and refresh
            $("#detailsPanel").addClass("d-none");
            $("#noSelectionPlaceholder").removeClass("d-none");
            loadRequests();

        } catch (err) {
            alert(`הגשת ההצעה נכשלה: ${err.message}`);
        } finally {
            $btn.prop("disabled", false);
            $spinner.addClass("d-none");
        }
    });

    // Refresh button
    $("#refreshRequestsBtn").click(loadRequests);

    // Initial load
    loadRequests();
};
