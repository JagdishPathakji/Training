# Copilot Instructions

## Project Guidelines
- For future work in the user's Training repository, Knowledge_Base is a MySQL 8.0 project using the `knowledge_base` schema. The DB model is a role-based knowledge/article platform: USER (BINARY(16) UUID PK, username/email/password_hash/created_at plus nullable bio) ↔ USER_ROLE ↔ ROLE; ARTICLE (BINARY(16) UUID PK, author_id, nullable current_published_version_id, created_at) with ARTICLE_VERSION (UUID PK, article_id, version_number, title, status_id, created_by, created_at) and ordered CONTENT_BLOCK rows by version (block type Text/Code/Image); categories and tags via ARTICLE_CATEGORY/ARTICLE_TAG; STATUS workflow Draft → Pending Editor Review → Needs Improvement/Rejected/Published; EDITORIAL_REVIEW records editor decision/feedback; USER_RATING is per user/article with DECIMAL(2,1) from 1–5, and USER_COMMENT stores comments. Lookup tables are ROLE, STATUS, BLOCK_TYPE, CATEGORY, TAG. UUIDs are generated with UUID_TO_BIN(UUID(),1), so .NET must map binary(16) carefully and use matching swap flag for BIN_TO_UUID/UUID_TO_BIN. Latest DB snapshot is DB/14_BackupRestore/03-09-2026.sql; schema scripts are in DB/02_Tables, alterations in DB/03_DDL, seeds in DB/04_DML, and `DB/summarized.sql` is a combined study/script file rather than the canonical schema. Verify discrepancies against the snapshot before ORM/API mapping: table scripts declare ARTICLE_VERSION.version_number globally UNIQUE but snapshot does not; the ALTER script adds idx_article_title while snapshot has idx_status_date; USER.bio and DECIMAL ratings are ALTER changes reflected in snapshot. Do not assume triggers/views/procedures are reliable API behavior: SQL drafts include apparent issues (e.g. trigger references missing archive/audit tables, view alias typo, and approval trigger needs atomic handling). Product flow includes authoring/versioning, editorial moderation/publishing, public published-article feed, categories/tags, ratings, comments, and metrics. The user wants this DB context retained for later .NET Web API implementation.

## .NET Framework to .NET 10 Migration
- Treat the Framework project and DB contents as read-only reference only.
- Preserve endpoint routes, HTTP verbs, request/response contracts, and Postman compatibility.
- Follow the specified folder/layer structure, validation/presave/save/delete/aftersave flow, and response envelope (IsError, Message, Data).
- Use naming style (objCategory, lstCategory) while matching existing comment style.
- Discuss the migration plan before making changes.
- Implement all production/API-compatible endpoints as class-based ASP.NET Core controller endpoints; include minimal APIs at only one location as a small isolated demo, not as the main endpoint implementation.
- Conduct a read-only review of the relevant existing API and its project structure broadly; do not assume the migration is limited to Category.

## Implementation Guidelines
- Do not edit any of the user's project files. 
- For implementation work, provide explanations, file-by-file instructions, and code for the user to apply manually; the user will make all changes themselves.