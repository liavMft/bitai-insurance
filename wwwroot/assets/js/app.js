window.initWizard = function() {
    "use strict";

    // ==========================================
    // State Variables
    // ==========================================
    let currentStep = 1;
    const totalSteps = 4;
    let selectedCoverage = "מקיף";
    let isVehicleFetched = false;

    // ==========================================
    // UI Event Handlers
    // ==========================================

    // Coverage Type Interactive Selector Card
    $(".coverage-box").click(function() {
        $(".coverage-box").removeClass("selected");
        $(this).addClass("selected");
        selectedCoverage = $(this).attr("data-value");
        $("#coverageType").val(selectedCoverage);
    });

    // Option Pill Buttons Selector
    $(document).on("click", ".option-pill-btn", function() {
        const $group = $(this).closest(".option-pill-group");
        $group.find(".option-pill-btn").removeClass("active");
        $(this).addClass("active");

        const targetSelector = $group.attr("data-target");
        const val = $(this).attr("data-val");
        if (targetSelector) {
            $(targetSelector).val(val);
        }
    });

    // ==========================================
    // License Plate Lookup (Server API integration)
    // ==========================================
    $("#fetchVehicleBtn").click(async function() {
        const plateRaw = $("#carPlateNumber").val().replace(/[^0-9]/g, "").trim();
        if (!plateRaw) {
            alert("נא להזין מספר רכב תחילה.");
            return;
        }

        const $btn = $(this);
        const $spinner = $("#fetchSpinner");
        const $btnText = $("#fetchBtnText");
        const $alert = $("#plate-lookup-alert");
        const $summary = $("#vehicleSpecsSummary");

        $spinner.removeClass("d-none");
        $btnText.text("מחלץ נתונים...");
        $btn.prop("disabled", true);
        $alert.addClass("d-none");
        $summary.addClass("d-none");
        isVehicleFetched = false;

        try {
            const res = await fetch(`/api/vehicle/${encodeURIComponent(plateRaw)}`);

            if (res.status === 404) {
                handleFetchNotFound($alert);
                return;
            }

            if (!res.ok) {
                throw new Error(`שגיאת שרת: ${res.status}`);
            }

            const data = await res.json();

            if (!data.found) {
                handleFetchNotFound($alert);
                return;
            }

            // Populate form hidden/collapse values for database serialization
            $("#carYear").val(data.year || "");
            $("#carManufacturer").val(data.manufacturer || "");
            $("#carModel").val(data.model || "");
            $("#carType").val(data.type || "");

            // Populate summary card values
            const manufacturerName = data.manufacturer || "לא ידוע";
            $("#summary-make").text(manufacturerName);
            $("#summary-model").text(data.model || "לא ידוע");
            $("#summary-year").text(data.year || "לא ידוע");
            $("#summary-type").text(data.type || "נוסעים");

            // Resolve Logo mapping (Case-insensitive matches for Israeli gov database records)
            const LOGO_MAPPING = {
                "TOYOTA": "toyota.svg",
                "טויוטה": "toyota.svg",
                "טויטה": "toyota.svg",
                "MAZDA": "mazda.svg",
                "מאזדה": "mazda.svg",
                "מזדה": "mazda.svg",
                "HYUNDAI": "hyundai.svg",
                "יונדאי": "hyundai.svg",
                "היונדאי": "hyundai.svg",
                "TESLA": "tesla.svg",
                "טסלה": "tesla.svg",
                "KIA": "kia.svg",
                "קיה": "kia.svg",
                "SKODA": "skoda.svg",
                "סקודה": "skoda.svg",
                "ALFA ROMEO": "alfa-romeo.svg",
                "אלפא רומיאו": "alfa-romeo.svg",
                "אלפא": "alfa-romeo.svg"
            };

            console.log("BitAi DB Debug - Resolved manufacturer name:", manufacturerName);

            const manufacturerClean = manufacturerName.trim().toUpperCase();
            let logoFile = null;
            
            // Check direct mapping
            if (LOGO_MAPPING[manufacturerClean]) {
                logoFile = LOGO_MAPPING[manufacturerClean];
            } else {
                // Check substring mapping
                for (const key in LOGO_MAPPING) {
                    if (manufacturerClean.includes(key.toUpperCase())) {
                        logoFile = LOGO_MAPPING[key];
                        break;
                    }
                }
            }

            if (logoFile) {
                $("#manufacturerLogo").attr("src", `/assets/images/logos/${logoFile}`);
                $("#summaryLogoCol").show();
                $("#summarySpecsCol").removeClass("col-md-12").addClass("col-md-9");
            } else {
                $("#summaryLogoCol").hide();
                $("#summarySpecsCol").removeClass("col-md-9").addClass("col-md-12");
            }

            // Display specs summary and success message
            $summary.removeClass("d-none");
            $alert.removeClass("d-none alert-warning alert-danger").addClass("alert-success")
                  .text(`✓ פרטי הרכב נטענו בהצלחה מהמאגר הממשלתי.`);
            
            isVehicleFetched = true;

            // Collapse the manual entries card if open
            const collapseEl = document.getElementById('manualVehicleCollapse');
            const bsCollapse = bootstrap.Collapse.getInstance(collapseEl);
            if (bsCollapse) {
                bsCollapse.hide();
            }

        } catch (err) {
            $alert.removeClass("d-none alert-success").addClass("alert-danger")
                  .text(`שגיאה בשליפת הנתונים: ${err.message}`);
        } finally {
            $spinner.addClass("d-none");
            $btnText.text("משוך פרטים ממאגר הרישוי 🔍");
            $btn.prop("disabled", false);
        }
    });

    function handleFetchNotFound($alert) {
        $alert.removeClass("d-none alert-success").addClass("alert-warning")
              .text("לא נמצאו פרטי רכב במאגר הרישוי. אנא מלא את פרטי הרכב ידנית למטה.");
        
        // Expand the manual entry card
        const collapseEl = document.getElementById('manualVehicleCollapse');
        const bsCollapse = bootstrap.Collapse.getOrCreateInstance(collapseEl);
        bsCollapse.show();
    }

    // ==========================================
    // Multi-Step Navigation & Validation
    // ==========================================

    function updateStepUI() {
        // Toggle step tab visibility
        $(".step-tab").removeClass("active");
        $(`#step-tab-${currentStep}`).addClass("active");

        // Toggle progress indicator nodes
        $(".step-node").removeClass("active completed");
        for (let i = 1; i <= totalSteps; i++) {
            const $node = $(`#step-node-${i}`);
            if (i < currentStep) {
                $node.addClass("completed");
            } else if (i === currentStep) {
                $node.addClass("active");
            }
        }

        // Fill progress line width
        const fillPercentage = ((currentStep - 1) / (totalSteps - 1)) * 100;
        $("#step-progress-line").css("width", `${fillPercentage}%`);

        // Manage footer buttons
        if (currentStep === 1) {
            $("#btn-step-prev").addClass("d-none");
        } else {
            $("#btn-step-prev").removeClass("d-none");
        }

        if (currentStep === totalSteps) {
            $("#btn-step-next").addClass("d-none");
            $("#submitBtn").removeClass("d-none");
        } else {
            $("#btn-step-next").removeClass("d-none").text("המשך לשלב הבא");
            $("#submitBtn").addClass("d-none");
        }
    }

    function validateStep(step) {
        if (step === 1) {
            const plate = String($("#carPlateNumber").val() || "").trim();
            if (!plate) {
                alert("נא להזין מספר רישוי לרכב.");
                return false;
            }
            
            const make = String($("#carManufacturer").val() || "").trim();
            const year = String($("#carYear").val() || "").trim();
            
            // If the user hasn't successfully fetched the plate, they must enter them manually
            if (!isVehicleFetched && (!make || !year)) {
                alert("לא בוצעה שליפת רכב מוצלחת. נא להזין יצרן רכב ושנת ייצור ידנית (פתח את כפתור 'פרטי רכב נוספים').");
                return false;
            }
        } else if (step === 2) {
            const fullName = String($("#driverFullName").val() || "").trim();
            const phone = String($("#driverPhone").val() || "").trim();
            const age = String($("#driverAge").val() || "").trim();
            const licenseYears = String($("#licenseYears").val() || "").trim();
            
            if (!fullName || !phone) {
                alert("נא להזין שם מלא ומספר טלפון נייד.");
                return false;
            }
            if (!age || !licenseYears) {
                alert("נא למלא גיל נהג וותק רישיון נהיגה.");
                return false;
            }
        }
        return true;
    }

    $("#btn-step-next").click(function() {
        if (!validateStep(currentStep)) return;

        if (currentStep < totalSteps) {
            currentStep++;
            updateStepUI();
            window.scrollTo({ top: 0, behavior: "smooth" });
        }
    });

    $("#btn-step-prev").click(function() {
        if (currentStep > 1) {
            currentStep--;
            updateStepUI();
            window.scrollTo({ top: 0, behavior: "smooth" });
        }
    });

    // Let user navigate by clicking step indicators directly if validated
    $(".step-node").click(function() {
        const targetStep = parseInt($(this).attr("data-step"));
        if (targetStep < currentStep) {
            currentStep = targetStep;
            updateStepUI();
        } else if (targetStep > currentStep) {
            let validated = true;
            for (let s = currentStep; s < targetStep; s++) {
                if (!validateStep(s)) {
                    validated = false;
                    break;
                }
            }
            if (validated) {
                currentStep = targetStep;
                updateStepUI();
            }
        }
    });

    // ==========================================
    // Form Submission
    // ==========================================

    $("#submitBtn").click(async function(e) {
        e.preventDefault();

        // 1. Gather values and construct JSON payload
        const plate = String($("#carPlateNumber").val() || "").trim();
        const year = toInt($("#carYear").val());
        const manufacturer = String($("#carManufacturer").val() || "").trim();
        const model = String($("#carModel").val() || "").trim();
        const type = String($("#carType").val() || "").trim();

        const fullName = String($("#driverFullName").val() || "").trim();
        const phone = String($("#driverPhone").val() || "").trim();
        const email = String($("#driverEmail").val() || "").trim();
        const age = toInt($("#driverAge").val());
        const licenseYears = toInt($("#licenseYears").val());
        const claims = toInt($("#claimsLast3Years").val()) || 0;

        const continuousInsurance = $("#continuousInsurance").val() === "true";
        const hasClaims = $("#hasClaims").val() === "true";
        const licenseRevocations = String($("#licenseRevocations").val() || "0").trim();
        const bodilyInjuryAccidents = String($("#bodilyInjuryAccidents").val() || "0").trim();

        const deductible = toDecimal($("#preferredDeductible").val());
        const notes = String($("#notes").val() || "").trim();

        const glass = $("#glassCoverage").prop("checked") || false;
        const roadside = $("#roadsideAssistance").prop("checked") || false;
        const replacement = $("#replacementCar").prop("checked") || false;

        if (!fullName || !phone) {
            alert("נא להזין שם מלא ומספר טלפון נייד בשלב 2.");
            return;
        }

        const payload = {
            carPlateNumber: plate,
            carYear: year,
            carManufacturer: manufacturer,
            carModel: model,
            carType: type,
            driverFullName: fullName,
            driverPhone: phone,
            driverEmail: email ? email : null,
            driverAge: age,
            licenseYears: licenseYears,
            claimsLast3Years: claims,
            continuousInsuranceLast3Years: continuousInsurance,
            hasClaimsLast3Years: hasClaims,
            licenseRevocationsLast3Years: licenseRevocations,
            bodilyInjuryAccidentsLast3Years: bodilyInjuryAccidents,
            coverageType: selectedCoverage,
            glassCoverage: glass,
            roadsideAssistance: roadside,
            replacementCar: replacement,
            preferredDeductible: deductible,
            notes: notes ? notes : null
        };

        // Loading UI state
        const $btn = $(this);
        const $spinner = $("#submitSpinner");
        $spinner.removeClass("d-none");
        $btn.prop("disabled", true);

        try {
            const res = await fetch("/api/insurancerequest", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });

            if (!res.ok) {
                const txt = await res.text();
                throw new Error(txt || `שגיאת שרת: ${res.status}`);
            }

            const data = await res.json();

            // Transition from Wizard Form to Live Bids Dashboard
            $("#insuranceFormCard").addClass("d-none");
            $("#bidsDashboardCard").removeClass("d-none");
            startBidsPolling(data.id);

        } catch (err) {
            alert(`שמירת הבקשה נכשלה: ${err.message}`);
        } finally {
            $spinner.addClass("d-none");
            $btn.prop("disabled", false);
        }
    });

    // ==========================================
    // Live Bids Polling Loop (Phase 2)
    // ==========================================
    let pollingInterval = null;

    function startBidsPolling(requestId) {
        $("#dash-request-id").text(requestId);
        
        // Initial immediate load
        fetchBids(requestId);
        
        // Poll database every 5 seconds for new agent bids
        pollingInterval = setInterval(function() {
            fetchBids(requestId);
        }, 5000);
    }

    async function fetchBids(requestId) {
        try {
            const res = await fetch(`/api/agent/request/${requestId}/bids`);
            if (!res.ok) throw new Error("שגיאה בשליפת הצעות מחיר");
            
            const bids = await res.json();
            renderBids(bids);
        } catch (err) {
            console.error("Bids polling error:", err);
        }
    }

    function renderBids(bids) {
        const $container = $("#bidsListContainer");
        if (bids.length === 0) {
            return; // Keep showing waiting loader placeholder
        }
        
        $container.empty();

        bids.forEach(bid => {
            const monthlyFormatted = bid.monthlyPayment.toFixed(2);
            const annualFormatted = bid.annualPremium.toFixed(2);
            const deductibleFormatted = bid.deductible.toFixed(2);
            const compFormatted = (bid.comprehensivePremium || 0).toFixed(2);
            const mandFormatted = (bid.mandatoryPremium || 0).toFixed(2);
            const policySummary = bid.policySummary || "פוליסה תקנית מורחבת (כולל שמשות וגרירה)";
            
            const card = `
                <div class="card p-4 border rounded-3 shadow-sm bg-white animate-fade-in mb-3">
                    <div class="row align-items-center g-3">
                        <div class="col-md-3 text-center border-md-left">
                            <h5 class="fw-extrabold text-primary m-0">${bid.companyName}</h5>
                            <span class="text-muted small">הצעה מאת: ${bid.agentName}</span>
                        </div>
                        <div class="col-md-6 border-md-left">
                            <h6 class="fw-bold text-dark border-bottom pb-2">📋 פירוט כיסוי ומחירים בנפרד</h6>
                            <div class="row g-2 mb-2 small">
                                <div class="col-6"><span class="text-muted">מקיף / צד ג':</span> <strong class="text-primary">${compFormatted} ₪</strong></div>
                                <div class="col-6"><span class="text-muted">ביטוח חובה:</span> <strong class="text-primary">${mandFormatted} ₪</strong></div>
                                <div class="col-12"><span class="text-muted">השתתפות עצמית:</span> <strong class="text-dark">${deductibleFormatted} ₪</strong></div>
                            </div>
                            <p class="small text-muted mb-0 border-top pt-2"><em>${policySummary}</em></p>
                        </div>
                        <div class="col-md-3 text-center">
                            <div class="text-muted small">מחיר כולל לחודש</div>
                            <div class="fs-3 fw-extrabold text-success mb-1">${monthlyFormatted} ₪</div>
                            <div class="text-muted small mb-2">סה"כ שנתי: ${annualFormatted} ₪</div>
                            <button class="btn btn-sm btn-success px-4 py-2 w-100 fw-bold" onclick="alert('בחירתך נשלחה בהצלחה! סוכן ביטוח מטעם ${bid.companyName} ייצור קשר טלפוני מיידי.');">בחר הצעה זו 📞</button>
                        </div>
                    </div>
                </div>
            `;
            $container.append(card);
        });
    }

    // Helpers
    function toInt(v) {
        if (v === null || v === undefined || v === "") return null;
        const n = parseInt(v, 10);
        return isNaN(n) ? null : n;
    }

    function toDecimal(v) {
        if (v === null || v === undefined || v === "") return null;
        const n = parseFloat(v);
        return isNaN(n) ? null : n;
    }

    // Initialize UI step layout
    updateStepUI();
};
