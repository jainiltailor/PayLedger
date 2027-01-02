-- One row per Idempotency-Key a client has used. The row is written in the same SQL transaction as
-- the ledger entries, so a key is saved if and only if its money moved. The primary key makes a second
-- request with the same key wait for the first, then find its saved response instead of moving money again.
CREATE TABLE ledger.IdempotencyKeys
(
    -- nvarchar, like the parameters SqlClient sends for .NET strings, so lookups seek on the key.
    -- With varchar, every lookup converted each row's key and scanned the table, locking rows that
    -- other requests had just inserted: under load that deadlocked almost every transfer.
    IdempotencyKey nvarchar(100)     NOT NULL CONSTRAINT PK_IdempotencyKeys PRIMARY KEY,
    -- SHA-256 of the endpoint and request body, so a reused key with a different request is refused.
    RequestHash    binary(32)        NOT NULL,
    StatusCode     int               NULL,
    ResponseBody   nvarchar(max)     NULL,
    Location       varchar(200)      NULL,
    TransactionId  bigint            NULL CONSTRAINT FK_IdempotencyKeys_Transactions REFERENCES ledger.Transactions (Id),
    CreatedAt      datetimeoffset(3) NOT NULL CONSTRAINT DF_IdempotencyKeys_CreatedAt DEFAULT (SYSDATETIMEOFFSET())
);
