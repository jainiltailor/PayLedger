# PayLedger: Task List

Work through the tasks in order, as many per day as time allows. Each task is one GitHub issue, one branch and one pull request. Task numbers match issue numbers.

**Total:** about 14.5 hours of JK's time, built alongside the other portfolio projects

## v0.1.0: Balanced ledger (4.5 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 1 | Project setup | 1 | Choose the names and codes of the system accounts | `docker compose up` starts the API and SQL Server, CI builds and tests every pull request, and one test runs against a real SQL Server in a container |
| 2 | Accounts and money | 1 | Write the rule that rejects zero, negative and part-penny amounts | Accounts can be opened and read, amounts are whole pence, and invalid accounts and amounts are rejected clearly |
| 3 | Double-entry ledger | 1.5 | Write the test that inserts an unbalanced transaction directly with SQL and expects the database to refuse it | A transaction and its entries are saved in one SQL transaction, and entries that don't sum to zero are rejected by the ledger code and by the database |
| 4 | Deposits, withdrawals and balances | 1 | Write the "can't withdraw more than the balance" rule | Money enters and leaves only through the system account, and an account's balance equals the sum of its entries |

## v0.2.0: Safe transfers (5 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 5 | Transfers | 1.5 | Write the "not enough funds" rule | A transfer debits one account and credits another in one SQL transaction, locks both accounts lowest id first, and is refused when funds are short |
| 6 | Concurrency proof | 1 | Lock the accounts in request order instead of lowest id first, see the opposing-transfers test fail, restore it | 500 £1 transfers at once from £100 give exactly 100 successes, and 200 opposing transfers give 0 errors with the total unchanged |
| 7 | Safe retries | 1.5 | Send the same key twice, then with a different body, and test both results | The same `Idempotency-Key` returns the first result, a different body with that key is refused, and 20 copies at once create one transaction |
| 8 | All or nothing | 1 | Choose where the forced failure happens and test it | A failure after the entries are written and before the balances are updated saves nothing, and a retry after a lost response returns the saved result |

## v0.3.0: Audit history (3 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 9 | Append-only ledger and reversals | 1 | Write the "a transaction can be reversed only once" rule | `UPDATE` and `DELETE` on the ledger tables fail for the app's database role and are refused by a trigger, and a mistake is corrected by a reversal transaction |
| 10 | Audit trail and statements | 1 | Choose what a statement line shows | Every transaction records who, when and why, and a statement shows each entry with a running balance and the balance on a past date |
| 11 | Reconciliation | 1 | Corrupt a stored balance with SQL and check reconciliation reports it | A check proves all entries sum to zero, every transaction balances and every stored balance matches its entries, also after 10,000 random transfers with forced failures and retries |

## v1.0.0: Release (2 hours)

| # | Task | Hours | JK's part | Done when |
|---|---|---|---|---|
| 12 | Load test | 1 | Record the measured results | Transfers per second and the 95th percentile time are measured with k6 and published, good or bad, and reconciliation passes afterwards |
| 13 | README and demo | 1 | Write the "Why I built it" section | A recruiter understands it in two minutes |

## Interview questions

Claude asks these at the end of each task and corrects the answers. The answers are kept in `private/PayLedger-Interview-Questions.md`, which Git ignores.

| # | Question 1 | Question 2 |
|---|---|---|
| 1 | Why run the tests against a real SQL Server in a container instead of an in-memory database? | What does Docker Compose give you here that running SQL Server on your PC doesn't? |
| 2 | Why store money as whole pence in a `bigint` instead of a `decimal` or `double`? | What goes wrong if an API accepts £10.005? |
| 3 | What is double-entry bookkeeping, and why must every transaction's entries sum to zero? | Why check the balance rule in the database as well as in C#? |
| 4 | Why does a deposit need a system account on the other side? | Why calculate a balance from its entries instead of trusting a stored number? |
| 5 | Why lock the two accounts lowest id first? What happens if you don't? | What do `UPDLOCK` and `ROWLOCK` do, and why not use the `SERIALIZABLE` isolation level for everything? |
| 6 | How does the test make 500 requests arrive at the same moment? | Why is "0 errors" part of the target, and not only "exactly 100 succeed"? |
| 7 | Why must the idempotency key be saved in the same SQL transaction as the entries? | Why refuse the same key with a different body instead of applying it? |
| 8 | What does "atomic" mean for a transfer, and how does the test prove it? | A client times out and doesn't know if its transfer happened. What should it do, and what does PayLedger do? |
| 9 | Why correct a mistake with a reversal instead of editing or deleting the entry? | How do database permissions and triggers stop history being changed, and which one would you trust more? |
| 10 | How do you work out an account's balance on a past date? | What must an audit record contain to be useful to an auditor? |
| 11 | What does reconciliation check, and what would each kind of failure tell you? | If reconciliation found a stored balance that didn't match its entries, what would you do? |
| 12 | What limited the number of transfers per second, and how did you find out? | Why run reconciliation after the load test? |
| 13 | How would you explain PayLedger's guarantees to someone who isn't technical? | What would you change before using PayLedger with real money? |

## Start the next task only when

- The current pull request is merged and its tests pass
- JK can answer the two interview questions

## Release review (JK writes one for each release, kept private)

- **Planned:**
- **Delivered:**
- **What changed and why:**
- **Hardest decision:**
- **What I would do differently:**
