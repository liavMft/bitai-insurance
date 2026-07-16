/* global app.js - BitAi Insurance multi-step form */
$(function () {
  "use strict";

  let currentStep = 1;
  const totalSteps = 3;

  // ──────────────────────────────────────────────
  // Step rendering
  // ──────────────────────────────────────────────
  function renderStep() {
    // Sections
    $(".form-step").addClass("d-none");
    $(`.form-step[data-step='${currentStep}']`).removeClass("d-none");

    // Stepper circles & labels
    $(".step-item").each(function () {
      const stepNum = parseInt($(this).data("step"), 10);
      $(this).removeClass("active done");
      if (stepNum === currentStep) $(this).addClass("active");
      else if (stepNum < currentStep) $(this).addClass("done");
    });

    // Connectors
    $(".step-connector").each(function (i) {
      // connector i sits between step (i+1) and step (i+2)
      $(this).toggleClass("done", currentStep > i + 1);
    });

    // Navigation buttons
    if (currentStep === 1) {
      $("#prevBtn").hide();
    } else {
      $("#prevBtn").show();
    }
    $("#nextBtn").toggleClass("d-none", currentStep === totalSteps);
    $("#submitBtn").toggleClass("d-none", currentStep !== totalSteps);
  }

  // ──────────────────────────────────────────────
  // Message helper
  // ──────────────────────────────────────────────
  function showMessage(type, text) {
    const el = $("#resultMessage");
    el.removeClass("d-none alert-success alert-danger alert-info")
      .addClass(type === "success" ? "alert-success" : (type === "info" ? "alert-info" : "alert-danger"))
      .html(text);
    el[0].scrollIntoView({ behavior: "smooth", block: "nearest" });
  }

  function hideMessage() {
    $("#resultMessage").addClass("d-none");
  }

  // ──────────────────────────────────────────────
  // Navigation
  // ──────────────────────────────────────────────
  $("#nextBtn").on("click", function () {
    hideMessage();
    if (currentStep < totalSteps) {
      currentStep++;
      renderStep();
      window.scrollTo({ top: 0, behavior: "smooth" });
    }
  });

  $("#prevBtn").on("click", function () {
    hideMessage();
    if (currentStep > 1) {
      currentStep--;
      renderStep();
      window.scrollTo({ top: 0, behavior: "smooth" });
    }
  });

  // ──────────────────────────────────────────────
  // Fetch vehicle details by plate
  // ──────────────────────────────────────────────
  $("#fetchVehicleBtn").on("click", async function () {
    const plate = $("#carPlateNumber").val().trim();
    if (!plate) {
      showMessage("error", "יש להזין מספר רכב לפני השליפה.");
      return;
    }

    // Loading state
    $("#fetchSpinner").removeClass("d-none");
    $("#fetchBtnText").text("טוען...");
    $("#fetchVehicleBtn").prop("disabled", true);

    try {
      const res = await fetch(`/api/vehicle/${encodeURIComponent(plate)}`);

      if (res.status === 404) {
        showMessage("info", "לא נמצאו פרטי רכב לשלוחית זו. ניתן להמשיך בהזנה ידנית.");
        return;
      }

      if (!res.ok) {
        throw new Error(`שגיאת שרת: ${res.status}`);
      }

      const data = await res.json();

      if (!data.found) {
        showMessage("info", "לא נמצאו פרטי רכב. ניתן להמשיך בהזנה ידנית.");
        return;
      }

      if (data.year)         $("#carYear").val(data.year);
      if (data.manufacturer) $("#carManufacturer").val(data.manufacturer);
      if (data.model)        $("#carModel").val(data.model);
      if (data.type)         $("#carType").val(data.type);

      showMessage("success", "✓ פרטי הרכב נטענו בהצלחה.");
    } catch (err) {
      showMessage("error", `שגיאה בשליפת פרטי רכב: ${err.message}`);
    } finally {
      $("#fetchSpinner").addClass("d-none");
      $("#fetchBtnText").text("משוך פרטים");
      $("#fetchVehicleBtn").prop("disabled", false);
    }
  });

  // ──────────────────────────────────────────────
  // Form submission
  // ──────────────────────────────────────────────
  $("#insuranceForm").on("submit", async function (e) {
    e.preventDefault();
    hideMessage();

    const payload = {
      carPlateNumber:    $("#carPlateNumber").val().trim(),
      carYear:           toInt($("#carYear").val()),
      carManufacturer:   $("#carManufacturer").val().trim(),
      carModel:          $("#carModel").val().trim(),
      carType:           $("#carType").val().trim(),

      driverFullName:    $("#driverFullName").val().trim(),
      driverPhone:       $("#driverPhone").val().trim(),
      driverEmail:       $("#driverEmail").val().trim(),
      driverAge:         toInt($("#driverAge").val()),
      licenseYears:      toInt($("#licenseYears").val()),
      claimsLast3Years:  toInt($("#claimsLast3Years").val()),

      coverageType:          $("#coverageType").val(),
      glassCoverage:         $("#glassCoverage").is(":checked"),
      roadsideAssistance:    $("#roadsideAssistance").is(":checked"),
      replacementCar:        $("#replacementCar").is(":checked"),
      preferredDeductible:   toDecimal($("#preferredDeductible").val()),
      notes:                 $("#notes").val().trim()
    };

    // Loading state
    $("#submitSpinner").removeClass("d-none");
    $("#submitBtn").prop("disabled", true);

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
      showMessage(
        "success",
        `✓ הבקשה נשמרה בהצלחה! <strong>מספר פנייה: ${data.id}</strong><br>נציג יצור איתך קשר בהקדם.`
      );

      // Reset form to start
      $("#insuranceForm")[0].reset();
      currentStep = 1;
      renderStep();
      window.scrollTo({ top: 0, behavior: "smooth" });

    } catch (err) {
      showMessage("error", `שמירת הבקשה נכשלה: ${err.message}`);
    } finally {
      $("#submitSpinner").addClass("d-none");
      $("#submitBtn").prop("disabled", false);
    }
  });

  // ──────────────────────────────────────────────
  // Helpers
  // ──────────────────────────────────────────────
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

  // Initial render
  renderStep();
});
