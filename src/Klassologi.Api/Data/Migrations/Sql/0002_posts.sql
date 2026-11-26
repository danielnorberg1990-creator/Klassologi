-- 0002: anslagstavla – inlägg, kommentarer och reaktioner (MVP lager 3).
-- Soft delete (deleted_at) gör att moderering (UC-12) kan auditeras.

CREATE TABLE posts (
    id             BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    class_id       BIGINT UNSIGNED NOT NULL,
    author_user_id BIGINT UNSIGNED NOT NULL,
    title          VARCHAR(200)    NOT NULL,
    body           MEDIUMTEXT      NOT NULL,
    created_at     DATETIME(6)     NOT NULL,
    updated_at     DATETIME(6)     NOT NULL,
    deleted_at     DATETIME(6)     NULL,
    PRIMARY KEY (id),
    KEY ix_posts_class_created (class_id, created_at),
    KEY ix_posts_author (author_user_id),
    CONSTRAINT fk_posts_class FOREIGN KEY (class_id) REFERENCES classes (id) ON DELETE CASCADE,
    CONSTRAINT fk_posts_author FOREIGN KEY (author_user_id) REFERENCES users (id)
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci;

CREATE TABLE post_comments (
    id             BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    post_id        BIGINT UNSIGNED NOT NULL,
    author_user_id BIGINT UNSIGNED NOT NULL,
    body           MEDIUMTEXT      NOT NULL,
    created_at     DATETIME(6)     NOT NULL,
    updated_at     DATETIME(6)     NOT NULL,
    deleted_at     DATETIME(6)     NULL,
    PRIMARY KEY (id),
    KEY ix_post_comments_post (post_id, created_at),
    KEY ix_post_comments_author (author_user_id),
    CONSTRAINT fk_post_comments_post FOREIGN KEY (post_id) REFERENCES posts (id) ON DELETE CASCADE,
    CONSTRAINT fk_post_comments_author FOREIGN KEY (author_user_id) REFERENCES users (id)
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci;

CREATE TABLE post_reactions (
    post_id    BIGINT UNSIGNED NOT NULL,
    user_id    BIGINT UNSIGNED NOT NULL,
    reaction   VARCHAR(10)     NOT NULL,
    created_at DATETIME(6)     NOT NULL,
    PRIMARY KEY (post_id, user_id, reaction),
    KEY ix_post_reactions_user (user_id),
    CONSTRAINT fk_post_reactions_post FOREIGN KEY (post_id) REFERENCES posts (id) ON DELETE CASCADE,
    CONSTRAINT fk_post_reactions_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT chk_post_reactions_reaction CHECK (reaction IN ('thumbs_up', 'heart', 'party', 'thinking', 'laugh', 'surprised', 'sad', 'pray'))
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci;