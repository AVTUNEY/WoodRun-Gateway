CREATE TABLE jwt_secrets (
    id uuid NOT NULL,
    created_at timestamp with time zone DEFAULT (CURRENT_TIMESTAMP(0) AT TIME ZONE 'UTC'::text),
    consumer_id uuid,
    key text,
    secret text,
    algorithm text,
    rsa_public_key text,
    tags text[],
    ws_id uuid
);

ALTER TABLE ONLY jwt_secrets
    ADD CONSTRAINT jwt_secrets_id_ws_id_unique UNIQUE (id, ws_id);

ALTER TABLE ONLY jwt_secrets
    ADD CONSTRAINT jwt_secrets_pkey PRIMARY KEY (id);

ALTER TABLE ONLY jwt_secrets
    ADD CONSTRAINT jwt_secrets_ws_id_key_unique UNIQUE (ws_id, key);

CREATE INDEX jwt_secrets_consumer_id_idx ON jwt_secrets USING btree (consumer_id);

CREATE INDEX jwt_secrets_secret_idx ON jwt_secrets USING btree (secret);

CREATE INDEX jwtsecrets_tags_idex_tags_idx ON jwt_secrets USING gin (tags);

CREATE TRIGGER jwtsecrets_sync_tags_trigger AFTER INSERT OR DELETE OR UPDATE OF tags ON jwt_secrets FOR EACH ROW EXECUTE FUNCTION sync_tags();

ALTER TABLE ONLY jwt_secrets
    ADD CONSTRAINT jwt_secrets_consumer_id_fkey FOREIGN KEY (consumer_id, ws_id) REFERENCES consumers(id, ws_id) ON DELETE CASCADE;

ALTER TABLE ONLY jwt_secrets
    ADD CONSTRAINT jwt_secrets_ws_id_fkey FOREIGN KEY (ws_id) REFERENCES workspaces(id);
