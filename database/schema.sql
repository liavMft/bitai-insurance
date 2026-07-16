-- BitAi Insurance Database Schema
-- Run this script against the bitai_insurance database after creating it

CREATE SCHEMA IF NOT EXISTS "BitAi";

CREATE TABLE IF NOT EXISTS "BitAi".car_insurance_requests
(
    id                   BIGSERIAL    PRIMARY KEY,

    -- Step 1: Vehicle details
    car_plate_number     VARCHAR(20)  NOT NULL,
    car_year             INT          NULL,
    car_manufacturer     VARCHAR(100) NULL,
    car_model            VARCHAR(150) NULL,
    car_type             VARCHAR(100) NULL,

    -- Step 2: Driver details
    driver_full_name     VARCHAR(120) NOT NULL,
    driver_phone         VARCHAR(30)  NOT NULL,
    driver_email         VARCHAR(120) NULL,
    driver_age           INT          NULL,
    license_years        INT          NULL,
    claims_last_3_years  INT          NULL,

    -- Step 3: Coverage details
    coverage_type        VARCHAR(20)  NOT NULL,
    glass_coverage       BOOLEAN      NOT NULL DEFAULT FALSE,
    roadside_assistance  BOOLEAN      NOT NULL DEFAULT FALSE,
    replacement_car      BOOLEAN      NOT NULL DEFAULT FALSE,
    preferred_deductible NUMERIC(12,2) NULL,
    notes                TEXT         NULL,

    created_at           TIMESTAMP    NOT NULL DEFAULT NOW()
);

COMMENT ON TABLE  "BitAi".car_insurance_requests                IS 'Car insurance request submissions from the web form';
COMMENT ON COLUMN "BitAi".car_insurance_requests.car_plate_number    IS 'Israeli vehicle plate number';
COMMENT ON COLUMN "BitAi".car_insurance_requests.coverage_type       IS 'Coverage type: חובה / צד ג / מקיף';
COMMENT ON COLUMN "BitAi".car_insurance_requests.created_at          IS 'Timestamp when the request was submitted';
