-- Double-entry bookkeeping: a transaction is a set of entries, one per account it touches.
-- Amounts are signed whole pence: positive adds money to an account, negative takes it away.
-- Every transaction's entries sum to zero, so money is only ever moved, never created or lost.
CREATE TABLE ledger.Transactions
(
    Id          bigint IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Transactions PRIMARY KEY,
    Kind        varchar(20)           NOT NULL CONSTRAINT CK_Transactions_Kind
                                               CHECK (Kind IN ('Deposit', 'Withdrawal', 'Transfer', 'Reversal')),
    Description nvarchar(200)         NOT NULL,
    CreatedAt   datetimeoffset(3)     NOT NULL CONSTRAINT DF_Transactions_CreatedAt DEFAULT (SYSDATETIMEOFFSET())
);

CREATE TABLE ledger.Entries
(
    Id            bigint IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Entries PRIMARY KEY,
    TransactionId bigint                NOT NULL CONSTRAINT FK_Entries_Transactions REFERENCES ledger.Transactions (Id),
    AccountId     int                   NOT NULL CONSTRAINT FK_Entries_Accounts REFERENCES ledger.Accounts (Id),
    AmountPence   bigint                NOT NULL CONSTRAINT CK_Entries_NotZero CHECK (AmountPence <> 0)
);

CREATE INDEX IX_Entries_TransactionId ON ledger.Entries (TransactionId) INCLUDE (AmountPence);
CREATE INDEX IX_Entries_AccountId ON ledger.Entries (AccountId, TransactionId) INCLUDE (AmountPence);
GO

-- The database's own check that every transaction balances, whatever code (or person) inserts the entries.
-- It runs once per INSERT statement and sees every entry of each transaction that statement touched,
-- so PayLedger writes all of a transaction's entries in one INSERT. Entries added one at a time are
-- refused, because the first one alone can never sum to zero.
CREATE TRIGGER ledger.TR_Entries_MustBalance ON ledger.Entries AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM ledger.Entries AS e
        WHERE e.TransactionId IN (SELECT TransactionId FROM inserted)
        GROUP BY e.TransactionId
        HAVING SUM(e.AmountPence) <> 0 OR COUNT(*) < 2)
    BEGIN
        THROW 50001, 'Unbalanced transaction: a transaction needs at least two entries, and they must sum to zero.', 1;
    END
END
