-- =============================================================================
-- CRMPP Operational Database — Schema Initialization
-- =============================================================================
-- This script is executed once when the PostgreSQL container is first created.
-- It defines the full operational schema for the webshop ↔ CRM sync platform.
--
-- Table groups:
--   raw_*              Raw import staging — one row per webshop payload received
--   customers / *      Normalized customer identity layer
--   orders / *         Cleaned, structured order and line-item data
--   crm_*              CRM sync state and job queue
--   sync_*             Synchronization run history and failure log
--   reporting_*        Pre-aggregated reporting snapshots
-- =============================================================================


-- ---------------------------------------------------------------------------
-- RAW IMPORT STAGING
-- Holds the original payloads from the webshop before they are processed.
-- Lets us reprocess any record without re-fetching from the webshop API.
-- ---------------------------------------------------------------------------

CREATE TABLE raw_webshop_orders (
    id                  UUID            PRIMARY KEY,
    webshop_order_id    TEXT            NOT NULL UNIQUE,
    payload             JSONB           NOT NULL,
    source_system       TEXT            NOT NULL DEFAULT 'webshop',
    received_at         TIMESTAMPTZ     NOT NULL,
    processed_at        TIMESTAMPTZ,
    sync_run_id         UUID,
    created_at          TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE raw_webshop_refunds (
    id                  UUID            PRIMARY KEY,
    webshop_refund_id   TEXT            NOT NULL UNIQUE,
    webshop_order_id    TEXT            NOT NULL,
    payload             JSONB           NOT NULL,
    received_at         TIMESTAMPTZ     NOT NULL,
    processed_at        TIMESTAMPTZ,
    sync_run_id         UUID,
    created_at          TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);


-- ---------------------------------------------------------------------------
-- CUSTOMER IDENTITY LAYER
-- customers            The canonical, deduplicated customer record.
-- customer_identities  One row per system-identity per customer
--                      (e.g. the same person seen in the webshop and CRM).
-- customer_merge_candidates  Pairs of customers detected as likely duplicates,
--                            queued for human review.
-- ---------------------------------------------------------------------------

CREATE TABLE customers (
    id                      UUID            PRIMARY KEY,

    primary_email           TEXT,
    normalized_email        TEXT,

    first_name              TEXT,
    last_name               TEXT,
    full_name               TEXT,

    phone_original          TEXT,
    phone_normalized        TEXT,

    country_code            TEXT,
    city                    TEXT,
    postal_code             TEXT,

    lifecycle_stage         TEXT            NOT NULL,

    total_orders            INT             NOT NULL DEFAULT 0,

    gross_revenue           NUMERIC(12,2)   NOT NULL DEFAULT 0,
    refunded_amount         NUMERIC(12,2)   NOT NULL DEFAULT 0,
    net_revenue             NUMERIC(12,2)   NOT NULL DEFAULT 0,

    first_order_at          TIMESTAMPTZ,
    last_order_at           TIMESTAMPTZ,

    last_synced_to_crm_at   TIMESTAMPTZ,

    is_active               BOOLEAN         NOT NULL DEFAULT TRUE,

    created_at              TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    updated_at              TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE customer_identities (
    id                      UUID            PRIMARY KEY,
    customer_id             UUID            NOT NULL REFERENCES customers(id),
    source_system           TEXT            NOT NULL,
    external_customer_id    TEXT,
    original_email          TEXT,
    normalized_email        TEXT,
    original_phone          TEXT,
    normalized_phone        TEXT,
    identity_confidence     NUMERIC(5,2),
    is_primary              BOOLEAN         NOT NULL DEFAULT FALSE,
    created_at              TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE customer_merge_candidates (
    id              UUID            PRIMARY KEY,
    customer_a_id   UUID            NOT NULL REFERENCES customers(id),
    customer_b_id   UUID            NOT NULL REFERENCES customers(id),
    match_score     NUMERIC(5,2)    NOT NULL,
    email_match     BOOLEAN         NOT NULL DEFAULT FALSE,
    phone_match     BOOLEAN         NOT NULL DEFAULT FALSE,
    name_match      BOOLEAN         NOT NULL DEFAULT FALSE,
    merge_status    TEXT            NOT NULL DEFAULT 'pending',
    reviewed_by     TEXT,
    reviewed_at     TIMESTAMPTZ,
    created_at      TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);


-- ---------------------------------------------------------------------------
-- ORDERS
-- orders       Cleaned, structured order records linked to normalized customers.
-- order_items  Individual line items per order.
-- refunds      Refunds applied against a specific order.
-- ---------------------------------------------------------------------------

CREATE TABLE orders (
    id                  UUID            PRIMARY KEY,
    webshop_order_id    TEXT            NOT NULL UNIQUE,
    customer_id         UUID            REFERENCES customers(id),
    order_status        TEXT            NOT NULL,
    currency            TEXT            NOT NULL,
    subtotal_amount     NUMERIC(12,2)   NOT NULL,
    shipping_amount     NUMERIC(12,2)   NOT NULL,
    discount_amount     NUMERIC(12,2)   NOT NULL,
    tax_amount          NUMERIC(12,2)   NOT NULL,
    gross_total         NUMERIC(12,2)   NOT NULL,
    refunded_total      NUMERIC(12,2)   NOT NULL DEFAULT 0,
    net_total           NUMERIC(12,2)   NOT NULL,
    payment_provider    TEXT,
    payment_reference   TEXT,
    source_system       TEXT            NOT NULL DEFAULT 'webshop',
    ordered_at          TIMESTAMPTZ     NOT NULL,
    updated_at          TIMESTAMPTZ     NOT NULL,
    imported_at         TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    sync_run_id         UUID
);

CREATE TABLE order_items (
    id              UUID            PRIMARY KEY,
    order_id        UUID            NOT NULL REFERENCES orders(id),
    sku             TEXT,
    product_name    TEXT,
    quantity        INT             NOT NULL,
    unit_price      NUMERIC(12,2)   NOT NULL,
    tax_rate        NUMERIC(5,2),
    line_total      NUMERIC(12,2)   NOT NULL,
    created_at      TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE refunds (
    id                  UUID            PRIMARY KEY,
    webshop_refund_id   TEXT            NOT NULL UNIQUE,
    order_id            UUID            NOT NULL REFERENCES orders(id),
    refund_reason       TEXT,
    refund_amount       NUMERIC(12,2)   NOT NULL,
    refunded_at         TIMESTAMPTZ     NOT NULL,
    created_at          TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);


-- ---------------------------------------------------------------------------
-- CRM SYNC STATE
-- crm_customers   Current sync state for each customer in the CRM.
-- crm_sync_jobs   Individual push jobs — one per customer per sync attempt.
--                 Enables retry tracking and per-customer error visibility.
-- ---------------------------------------------------------------------------

CREATE TABLE crm_customers (
    id                  UUID            PRIMARY KEY,
    customer_id         UUID            NOT NULL REFERENCES customers(id),
    crm_customer_id     TEXT            NOT NULL,
    crm_lifecycle_stage TEXT,
    crm_last_synced_at  TIMESTAMPTZ,
    sync_status         TEXT            NOT NULL,
    last_sync_error     TEXT,
    created_at          TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE crm_sync_jobs (
    id              UUID            PRIMARY KEY,
    customer_id     UUID            NOT NULL REFERENCES customers(id),
    sync_action     TEXT            NOT NULL,
    sync_status     TEXT            NOT NULL,
    retry_count     INT             NOT NULL DEFAULT 0,
    error_message   TEXT,
    started_at      TIMESTAMPTZ     NOT NULL,
    finished_at     TIMESTAMPTZ,
    created_at      TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);


-- ---------------------------------------------------------------------------
-- SYNC ORCHESTRATION
-- sync_runs      One row per scheduled or manual sync run.
--                last_successful_cursor is used as the watermark for
--                incremental sync — the worker resumes from this point.
-- sync_failures  Individual record-level failures within a sync run.
--                Resolved when the record is successfully retried.
-- ---------------------------------------------------------------------------

CREATE TABLE sync_runs (
    id                      UUID            PRIMARY KEY,
    sync_type               TEXT            NOT NULL,
    started_at              TIMESTAMPTZ     NOT NULL,
    finished_at             TIMESTAMPTZ,
    sync_status             TEXT            NOT NULL,
    records_processed       INT             NOT NULL DEFAULT 0,
    records_failed          INT             NOT NULL DEFAULT 0,
    last_successful_cursor  TIMESTAMPTZ,
    error_summary           TEXT,
    created_at              TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE sync_failures (
    id                  UUID            PRIMARY KEY,
    sync_run_id         UUID            REFERENCES sync_runs(id),
    entity_type         TEXT            NOT NULL,
    external_reference  TEXT,
    failure_stage       TEXT,
    error_message       TEXT            NOT NULL,
    retry_count         INT             NOT NULL DEFAULT 0,
    resolved            BOOLEAN         NOT NULL DEFAULT FALSE,
    created_at          TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    resolved_at         TIMESTAMPTZ
);


-- ---------------------------------------------------------------------------
-- REPORTING SNAPSHOTS
-- reporting_daily_sales       Aggregated daily revenue and order metrics.
--                             One row per calendar day, regenerated each sync.
-- reporting_customer_metrics  Per-customer lifetime value snapshot.
--                             Used by the dashboard customer table.
-- ---------------------------------------------------------------------------

CREATE TABLE reporting_daily_sales (
    id                  UUID            PRIMARY KEY,
    report_date         DATE            NOT NULL UNIQUE,
    gross_revenue       NUMERIC(12,2)   NOT NULL,
    refunded_amount     NUMERIC(12,2)   NOT NULL,
    net_revenue         NUMERIC(12,2)   NOT NULL,
    order_count         INT             NOT NULL,
    average_order_value NUMERIC(12,2),
    new_customers       INT             NOT NULL,
    repeat_customers    INT             NOT NULL,
    generated_at        TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE TABLE reporting_customer_metrics (
    id                      UUID            PRIMARY KEY,
    customer_id             UUID            NOT NULL REFERENCES customers(id),
    total_orders            INT             NOT NULL,
    total_revenue           NUMERIC(12,2)   NOT NULL,
    refunded_amount         NUMERIC(12,2)   NOT NULL,
    net_revenue             NUMERIC(12,2)   NOT NULL,
    average_order_value     NUMERIC(12,2),
    first_order_at          TIMESTAMPTZ,
    last_order_at           TIMESTAMPTZ,
    customer_lifetime_days  INT,
    customer_segment        TEXT,
    calculated_at           TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);


-- ---------------------------------------------------------------------------
-- INDEXES
-- ---------------------------------------------------------------------------

CREATE INDEX idx_customers_normalized_email   ON customers(normalized_email);
CREATE INDEX idx_customers_phone_normalized   ON customers(phone_normalized);
CREATE INDEX idx_customers_lifecycle_stage    ON customers(lifecycle_stage);

CREATE INDEX idx_customer_identities_customer ON customer_identities(customer_id);
CREATE INDEX idx_customer_identities_email    ON customer_identities(normalized_email);

CREATE INDEX idx_merge_candidates_status      ON customer_merge_candidates(merge_status);

CREATE INDEX idx_orders_customer_id           ON orders(customer_id);
CREATE INDEX idx_orders_ordered_at            ON orders(ordered_at);
CREATE INDEX idx_orders_status                ON orders(order_status);
CREATE INDEX idx_orders_sync_run              ON orders(sync_run_id);

CREATE INDEX idx_order_items_order_id         ON order_items(order_id);

CREATE INDEX idx_refunds_order_id             ON refunds(order_id);

CREATE INDEX idx_crm_customers_customer_id    ON crm_customers(customer_id);
CREATE INDEX idx_crm_sync_jobs_customer_id    ON crm_sync_jobs(customer_id);
CREATE INDEX idx_crm_sync_jobs_status         ON crm_sync_jobs(sync_status);

CREATE INDEX idx_raw_orders_processed         ON raw_webshop_orders(processed_at);
CREATE INDEX idx_raw_refunds_processed        ON raw_webshop_refunds(processed_at);

CREATE INDEX idx_sync_failures_resolved       ON sync_failures(resolved);
CREATE INDEX idx_sync_failures_run            ON sync_failures(sync_run_id);

CREATE INDEX idx_reporting_customer_metrics   ON reporting_customer_metrics(customer_id);
