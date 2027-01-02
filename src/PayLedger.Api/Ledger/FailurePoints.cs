namespace PayLedger.Api.Ledger;

// Named moments in the middle of writing a movement. In normal running nothing happens there.
// Tests swap in an IFailurePoints that throws at one of them, to prove that a crash part-way
// through saves nothing, and that a crash after the commit loses nothing.
public interface IFailurePoints
{
    void Reached(string point);
}

public sealed class NoFailures : IFailurePoints
{
    public void Reached(string point)
    {
    }
}

public static class FailurePoint
{
    // The entries are written, the stored balances are not yet updated.
    public const string AfterEntries = "after-entries";

    // The entries and balances are written, the idempotency key's response is not yet saved.
    public const string AfterBalances = "after-balances";

    // Everything is written, the SQL transaction is not yet committed.
    public const string BeforeCommit = "before-commit";

    // Committed, but the response never reaches the client: the "lost response" case.
    public const string AfterCommit = "after-commit";
}
