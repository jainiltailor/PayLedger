-- Each account's current balance, kept so a balance can be read without adding up every entry.
-- It is a cache: the entries are the truth, every write updates both in one SQL transaction,
-- and reconciliation checks that they still agree.
CREATE TABLE ledger.AccountBalances
(
    AccountId     int               NOT NULL CONSTRAINT PK_AccountBalances PRIMARY KEY
                                             CONSTRAINT FK_AccountBalances_Accounts REFERENCES ledger.Accounts (Id),
    BalancePence  bigint            NOT NULL CONSTRAINT DF_AccountBalances_Balance DEFAULT (0),
    -- Only system accounts may go below zero: bank clearing is negative by the total customers hold.
    AllowNegative bit               NOT NULL,
    UpdatedAt     datetimeoffset(3) NOT NULL CONSTRAINT DF_AccountBalances_UpdatedAt DEFAULT (SYSDATETIMEOFFSET()),
    -- The database's own no-overdraft rule, whatever the C# code does.
    CONSTRAINT CK_AccountBalances_NoOverdraft CHECK (AllowNegative = 1 OR BalancePence >= 0)
);

-- Accounts opened before this migration get a balance row worked out from their entries.
INSERT INTO ledger.AccountBalances (AccountId, BalancePence, AllowNegative)
SELECT a.Id,
       COALESCE((SELECT SUM(e.AmountPence) FROM ledger.Entries AS e WHERE e.AccountId = a.Id), 0),
       CASE WHEN a.Kind = 'System' THEN 1 ELSE 0 END
FROM ledger.Accounts AS a;
