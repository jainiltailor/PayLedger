-- Every PayLedger table lives in the ledger schema, so later migrations can grant
-- the app's login exactly the permissions it needs on these tables and nothing else.
CREATE SCHEMA ledger;
