BEGIN;
CREATE TABLE idempotency_keys (
    key TEXT NOT NULL,
    user_id UUID NOT NULL REFERENCES users(id),
    endpoint TEXT NOT NULL,
    response_body JSONB NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (key, user_id, endpoint)
);

INSERT INTO schema_migrations(version) VALUES ('000004');

COMMIT;