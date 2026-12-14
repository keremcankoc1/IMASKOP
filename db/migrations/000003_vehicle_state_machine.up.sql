BEGIN;
ALTER TABLE vehicles DROP CONSTRAINT IF EXISTS vehicles_status_check;
ALTER TABLE vehicles
    ADD CONSTRAINT vehicles_status_check
    CHECK (status IN ('AVAILABLE', 'RESERVED', 'EN_ROUTE', 'IN_USE', 'MAINTENANCE'));
INSERT INTO schema_migrations(version) VALUES ('000003');
COMMIT;