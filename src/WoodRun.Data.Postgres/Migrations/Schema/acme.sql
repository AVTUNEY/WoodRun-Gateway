CREATE TABLE acme_storage (
    id uuid NOT NULL,
    key text,
    value text,
    created_at timestamp with time zone,
    ttl timestamp with time zone
);

ALTER TABLE ONLY acme_storage
    ADD CONSTRAINT acme_storage_key_key UNIQUE (key);

ALTER TABLE ONLY acme_storage
    ADD CONSTRAINT acme_storage_pkey PRIMARY KEY (id);

CREATE INDEX acme_storage_ttl_idx ON acme_storage USING btree (ttl);

CREATE TRIGGER acme_storage_ttl_trigger AFTER INSERT ON acme_storage FOR EACH STATEMENT EXECUTE FUNCTION batch_delete_expired_rows('ttl');
