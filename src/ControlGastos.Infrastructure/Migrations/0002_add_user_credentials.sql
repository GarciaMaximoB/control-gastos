-- Credentials for logging in with a username and a password.
-- Usernames are stored lowercase, so "Maximo" and "maximo" are the same user:
-- phone keyboards capitalize the first letter. The application lowercases them
-- before saving or searching; the CHECK makes the database reject any that slip through.
-- password_hash holds the full output of the password hasher (algorithm, salt and hash),
-- never the password itself.
ALTER TABLE users
    ADD COLUMN username text NOT NULL
        CONSTRAINT users_username_key UNIQUE
        CONSTRAINT users_username_lowercase CHECK (username = lower(username))
        CONSTRAINT users_username_not_empty CHECK (username <> ''),
    ADD COLUMN password_hash text NOT NULL;
