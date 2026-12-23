CREATE TABLE REFRESH_TOKEN
(
    token_id INT NOT NULL AUTO_INCREMENT,
    user_id BINARY(16) NOT NULL,
    family_id BINARY(16) NOT NULL,

    -- ascii is sufficient and ascii_bin does case sensitive comparision.
    token_hash CHAR(44)
        CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    created_at DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    expires_at DATETIME(6) NOT NULL,
    revoked_at DATETIME(6) NULL,

    replaced_by_token_id INT NULL,

    PRIMARY KEY (token_id),

    UNIQUE KEY uq_refresh_token_hash (token_hash),
    KEY idx_refresh_token_user (user_id),
    KEY idx_refresh_token_family (family_id),

    CONSTRAINT fk_refresh_token_user
        FOREIGN KEY (user_id)
        REFERENCES `USER`(user_id)
        ON DELETE CASCADE,

    CONSTRAINT fk_refresh_token_replacement
        FOREIGN KEY (replaced_by_token_id)
        REFERENCES REFRESH_TOKEN(token_id)
);