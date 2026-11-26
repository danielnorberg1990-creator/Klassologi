-- 0001: användare, klasser, medlemskap och inbjudningar (MVP lager 1–2).
-- Autentiseringsdata (lösenords-hash, SSO-subjekt) läggs till när Q2 är besvarad.

CREATE TABLE users (
    id               BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    normalized_email VARCHAR(255)    NOT NULL,
    email            VARCHAR(255)    NOT NULL,
    display_name     VARCHAR(100)    NOT NULL,
    created_at       DATETIME(6)     NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_users_normalized_email (normalized_email)
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci
  COMMENT = 'Användare. normalized_email är jämförelsefältet (invariant stor bokstav); se Technology.md.';

CREATE TABLE classes (
    id                 BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    name               VARCHAR(100)    NOT NULL,
    normalized_name    VARCHAR(100)    NOT NULL,
    created_by_user_id BIGINT UNSIGNED NULL,
    created_at         DATETIME(6)     NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_classes_normalized_name (normalized_name),
    KEY ix_classes_created_by (created_by_user_id),
    CONSTRAINT fk_classes_created_by FOREIGN KEY (created_by_user_id) REFERENCES users (id)
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci;

-- Arbetsantagande A2 (Q5): fyra klassroller.
CREATE TABLE class_memberships (
    class_id  BIGINT UNSIGNED NOT NULL,
    user_id   BIGINT UNSIGNED NOT NULL,
    role      VARCHAR(20)     NOT NULL,
    joined_at DATETIME(6)     NOT NULL,
    PRIMARY KEY (class_id, user_id),
    KEY ix_class_memberships_user (user_id),
    CONSTRAINT fk_class_memberships_class FOREIGN KEY (class_id) REFERENCES classes (id) ON DELETE CASCADE,
    CONSTRAINT fk_class_memberships_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT chk_class_memberships_role CHECK (role IN ('student', 'student_rep', 'teacher', 'admin'))
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci;

CREATE TABLE class_invites (
    id                 BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    class_id           BIGINT UNSIGNED NOT NULL,
    email              VARCHAR(255)    NOT NULL,
    normalized_email   VARCHAR(255)    NOT NULL,
    role               VARCHAR(20)     NOT NULL,
    created_by_user_id BIGINT UNSIGNED NOT NULL,
    created_at         DATETIME(6)     NOT NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uq_class_invites_class_email (class_id, normalized_email),
    KEY ix_class_invites_email (normalized_email),
    CONSTRAINT fk_class_invites_class FOREIGN KEY (class_id) REFERENCES classes (id) ON DELETE CASCADE,
    CONSTRAINT fk_class_invites_created_by FOREIGN KEY (created_by_user_id) REFERENCES users (id),
    CONSTRAINT chk_class_invites_role CHECK (role IN ('student', 'student_rep', 'teacher', 'admin'))
) ENGINE = InnoDB
  CHARACTER SET = utf8mb4
  COLLATE = utf8mb4_0900_ai_ci;