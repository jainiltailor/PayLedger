# PayLedger: Project Brief

**Owner:** Jainil Tailor
**Effort:** about 14.5 hours over 13 tasks, built alongside the other portfolio projects
**Status:** Draft for owner's edits

## Problem

Any system that holds money for its users (a wallet, a payroll tool, an insurer's claims payments) has to answer three questions at every moment: where is every penny, has any payment been applied twice, and who changed what. Systems that store a single balance column per account and update it in place can't answer them. A retry after a timeout pays twice, two transfers at the same moment overdraw an account, and a "fix" made directly in the database leaves no trace.

## Goal

An API that moves money between accounts using double-entry bookkeeping. Every transaction balances, no transfer is ever applied twice, an account never goes below zero, and the full history is kept and can't be edited. Each of these guarantees is proved by a test against a real SQL Server.

## Users

| User | Needs to |
|---|---|
| Client application (a wallet or payroll app) | Move money with one call, and retry safely when a response is lost |
| Finance or operations staff | See an account's statement and its balance on any past date |
| Auditor | Check that the books balance and see who made every change, and why |

## In scope

1. Accounts in one currency (GBP), with amounts held as whole pence
2. A double-entry ledger: every transaction has entries that sum to zero, checked by the API and by the database
3. Deposits and withdrawals through a system account, so money never appears from nowhere
4. Transfers between accounts in one SQL Server transaction, with no overdraft on customer accounts
5. Correct results under heavy concurrent load, with no deadlock failures
6. Idempotency: a repeated request with the same `Idempotency-Key` returns the first result and moves no more money
7. An append-only ledger: entries are never updated or deleted, and mistakes are corrected by reversal transactions
8. An audit trail of who did what, when and why, plus account statements and balance on a past date
9. A reconciliation check that proves the books balance and every stored balance matches its entries
10. A load test with published, measured results

## Out of scope

- Real payment networks (Faster Payments, cards, open banking)
- More than one currency and exchange rates
- Interest, fees and scheduled payments
- User login with an identity provider (SupplyGrid already shows Microsoft Entra ID); clients use API keys
- A web interface
- Deploying to Azure (it runs locally with Docker Compose)

## Design principles

- **The ledger is the truth.** A balance is the sum of its account's entries. The stored balance is a cache, updated in the same transaction and checked by reconciliation.
- **Never edit history.** Entries and transactions are insert-only, enforced by database permissions and triggers. A correction is a new transaction that reverses the old one.
- **Integers for money.** Amounts are `bigint` pence. No floating point anywhere.
- **The database enforces what matters.** Balancing, uniqueness of idempotency keys and the no-overdraft rule are checked in SQL Server, not only in C#.
- **Every guarantee has a test that proves it**, run against a real SQL Server in a container, as SupplyGrid did.

## Success measures

| Measure | Target |
|---|---|
| Balanced | A transaction whose entries don't sum to zero is rejected by the ledger code and, when inserted directly with SQL, by the database |
| No overdraft | 500 transfers of £1 sent at the same moment from an account holding £100: exactly 100 succeed, 400 are refused, 0 errors, final balance £0.00 |
| No deadlock failures | 200 transfers sent at the same moment in both directions between two accounts: 0 errors and the total held by the two accounts is unchanged |
| Never applied twice | 20 copies of one request with the same `Idempotency-Key`, sent at the same moment, create exactly 1 transaction; the same key with a different body is refused |
| All or nothing | A failure forced part-way through a transfer, after its entries are written and before the balances are updated, leaves 0 rows saved |
| History can't be edited | `UPDATE` and `DELETE` on the ledger tables fail for the app's database role, and a trigger refuses them for every login, proved by tests |
| Books balance | After 10,000 random transfers, including forced failures and retries, every entry across the ledger sums to £0.00 and every stored balance matches its entries |
| Audit | Every transaction and reversal records who made it, when and why, proved by a test |
| Speed | 95% of transfers finish in under 200 ms at 50 transfers a second on JK's PC |

These are targets. Publish only results that have been measured, including the speed result whether or not it meets the target.

## Milestones

| Release | Tasks | Effort | Outcome |
|---|---|---|---|
| v0.1.0 | 1 to 4 | 4.5 hours | Accounts and a balanced double-entry ledger |
| v0.2.0 | 5 to 8 | 5 hours | Safe transfers: no overdraft, no deadlock failures, never applied twice |
| v0.3.0 | 9 to 11 | 3 hours | Append-only history, reversals, audit trail, statements and reconciliation |
| v1.0.0 | 12 and 13 | 2 hours | Load test, README and demo |

## Risks

| Risk | Likelihood | Impact | Response |
|---|---|---|---|
| Time is shared with five other projects built at the same time | High | Medium | Finish one milestone before starting the next; cut scope in the order below |
| A milestone takes more than 1.5 times its planned hours | Medium | Medium | Cut the next item in the order below before starting the following milestone |
| Coursework takes time away | Medium | Medium | Same as above; the guarantees in v0.2.0 come first |
| Concurrency tests pass or fail at random | Medium | High | Release all requests together with a gate, as SupplyGrid did, and run each concurrency test 20 times before merging |
| Deadlocks under opposing transfers | Medium | High | Lock accounts in a fixed order (lowest id first) and prove it with the 200-transfer test |
| Too close to SupplyGrid's idempotency and audit work | Low | Medium | The new parts are double-entry, append-only history enforced by the database and reconciliation; the README says so |

**Cut scope in this order:** balance on a past date, the load test (keep the measured numbers from the concurrency tests instead), the random 10,000-transfer test (keep reconciliation itself). Never cut the balancing check, the no-overdraft and idempotency tests, append-only history or reconciliation.

## Definition of done

- It works locally and its tests pass
- The owner has run it and reviewed the code
- The owner has written or changed one part
- The owner can answer two interview questions about it
- It is merged through a pull request

## How it was built

Designed and reviewed by Jainil Tailor, and built with AI assistance.
