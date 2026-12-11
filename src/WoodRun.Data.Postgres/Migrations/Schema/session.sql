CREATE TABLE session_metadatas (
    id uuid NOT NULL,
    session_id uuid,
    sid text,
    subject text,
    audience text,
    created_at timestamp with time zone
);

CREATE TABLE sessions (
    id uuid NOT NULL,
    session_id text,
    expires integer,
    data text,
    created_at timestamp with time zone,
    ttl timestamp with time zone
);

ALTER TABLE ONLY session_metadatas
    ADD CONSTRAINT session_metadatas_pkey PRIMARY KEY (id);

ALTER TABLE ONLY sessions
    ADD CONSTRAINT sessions_pkey PRIMARY KEY (id);

ALTER TABLE ONLY sessions
    ADD CONSTRAINT sessions_session_id_key UNIQUE (session_id);

CREATE INDEX session_id_idx ON session_metadatas USING btree (session_id);

CREATE INDEX session_sessions_expires_idx ON sessions USING btree (expires);

CREATE INDEX sessions_ttl_idx ON sessions USING btree (ttl);

CREATE INDEX subject_audience_idx ON session_metadatas USING btree (subject, audience);

CREATE TRIGGER sessions_ttl_trigger AFTER INSERT ON sessions FOR EACH STATEMENT EXECUTE FUNCTION batch_delete_expired_rows('ttl');

ALTER TABLE ONLY session_metadatas
    ADD CONSTRAINT session_metadatas_session_id_fkey FOREIGN KEY (session_id) REFERENCES sessions(id) ON DELETE CASCADE;
