BEGIN;
ALTER TABLE vehicles DROP CONSTRAINT IF EXISTS vehicles_type_check;
ALTER TABLE vehicles
    ADD CONSTRAINT vehicles_type_check
    CHECK (type IN ('TRUCK', 'EXCAVATOR', 'BACKHOE', 'CRANE', 'DOZER', 'LOADER', 'TANKER', 'GENERATOR'));

ALTER TABLE requests DROP CONSTRAINT IF EXISTS requests_vehicle_type_check;
ALTER TABLE requests
    ADD CONSTRAINT requests_vehicle_type_check
    CHECK (vehicle_type IN ('TRUCK', 'EXCAVATOR', 'BACKHOE', 'CRANE', 'DOZER', 'LOADER', 'TANKER', 'GENERATOR'));

INSERT INTO schema_migrations(version) VALUES ('000006') ON CONFLICT DO NOTHING;
COMMIT;
