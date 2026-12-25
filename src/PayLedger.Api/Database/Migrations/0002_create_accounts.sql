-- One row per account. Money itself is never stored here: an account's money is the sum of its entries.
CREATE TABLE ledger.Accounts
(
    Id        int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Accounts PRIMARY KEY,
    Code      varchar(20)        NOT NULL CONSTRAINT UQ_Accounts_Code UNIQUE,
    Name      nvarchar(100)      NOT NULL,
    Kind      varchar(10)        NOT NULL CONSTRAINT CK_Accounts_Kind CHECK (Kind IN ('Customer', 'System')),
    -- One currency only (see the brief). The check makes a second currency a deliberate schema change.
    Currency  char(3)            NOT NULL CONSTRAINT DF_Accounts_Currency DEFAULT ('GBP')
                                          CONSTRAINT CK_Accounts_Currency CHECK (Currency = 'GBP'),
    CreatedAt datetimeoffset(3)  NOT NULL CONSTRAINT DF_Accounts_CreatedAt DEFAULT (SYSDATETIMEOFFSET()),
    -- Only system account codes may start with SYS-, so a customer can never open one.
    CONSTRAINT CK_Accounts_SystemCode CHECK ((Kind = 'System' AND Code LIKE 'SYS-%') OR (Kind = 'Customer' AND Code NOT LIKE 'SYS-%'))
);
