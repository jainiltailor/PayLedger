# Concurrency proof

PayLedger's tests send many requests at the same moment, through the whole API, to a real SQL Server 2022 in a container ([ConcurrencyTests.cs](../tests/PayLedger.Tests/Concurrency/ConcurrencyTests.cs)). Every request is created first and released together by a gate, so they really do arrive at once.

| Test | Result |
|---|---|
| 500 transfers of £1 from an account holding £100 | Exactly 100 succeed, 400 are refused, 0 errors; the account ends at £0.00 |
| 200 transfers between two accounts, 100 each way | All 200 succeed, 0 errors; both accounts end where they started |
| 100 withdrawals of £1 to £5 from £100 | 0 errors; the account never goes below zero |

## What the lock order does

Every movement locks the balances it changes with `UPDLOCK, ROWLOCK`, lowest account id first ([BalanceLocks.cs](../src/PayLedger.Api/Ledger/BalanceLocks.cs)).

To see why the order matters, the locks were taken in request order instead (the sending account first), and the 200-transfer test was run twice:

| Run | Succeeded | Failed |
|---|---|---|
| 1 | 65 | 135 |
| 2 | 20 | 180 |

A transfer from A to B held A and waited for B, while a transfer from B to A held B and waited for A. SQL Server found each of these deadlocks and ended one transaction to break it, so the request failed. With lowest id first, both transfers wait for the same first lock, and none fail.

Measured on JK's PC on 23 December 2026, with Docker Desktop and SQL Server 2022 Developer edition.
