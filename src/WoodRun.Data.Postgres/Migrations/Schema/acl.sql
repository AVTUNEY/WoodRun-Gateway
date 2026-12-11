CREATE TABLE acls (
    id uuid NOT NULL,
    created_at timestamp with time zone DEFAULT (CURRENT_TIMESTAMP(0) AT TIME ZONE 'UTC'::text),
    consumer_id uuid,
    "group" text,
    cache_key text,
    tags text[],
    ws_id uuid
);

ALTER TABLE ONLY acls
    ADD CONSTRAINT acls_cache_key_key UNIQUE (cache_key);

ALTER TABLE ONLY acls
    ADD CONSTRAINT acls_id_ws_id_unique UNIQUE (id, ws_id);

ALTER TABLE ONLY acls
    ADD CONSTRAINT acls_pkey PRIMARY KEY (id);

CREATE INDEX acls_consumer_id_idx ON acls USING btree (consumer_id);

CREATE INDEX acls_group_idx ON acls USING btree ("group");

CREATE INDEX acls_tags_idex_tags_idx ON acls USING gin (tags);

CREATE TRIGGER acls_sync_tags_trigger AFTER INSERT OR DELETE OR UPDATE OF tags ON acls FOR EACH ROW EXECUTE FUNCTION sync_tags();

ALTER TABLE ONLY acls
    ADD CONSTRAINT acls_consumer_id_fkey FOREIGN KEY (consumer_id, ws_id) REFERENCES consumers(id, ws_id) ON DELETE CASCADE;

ALTER TABLE ONLY acls
    ADD CONSTRAINT acls_ws_id_fkey FOREIGN KEY (ws_id) REFERENCES workspaces(id);
