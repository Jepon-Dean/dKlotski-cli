namespace dKlotski_cli;

internal readonly record struct Move(
    int BlockId,
    int FromX,
    int FromY,
    int ToX,
    int ToY);

internal enum SolverStatus
{
    Solved,
    Unsolvable
}

internal sealed class SolverResult
{
    private SolverResult(SolverStatus status, IReadOnlyList<Move> moves)
    {
        Status = status;
        Moves = moves;
    }

    public SolverStatus Status { get; }
    public bool IsSolved => Status == SolverStatus.Solved;
    public int? StepCount => IsSolved ? Moves.Count : null;
    public IReadOnlyList<Move> Moves { get; }

    public static SolverResult Solved(IEnumerable<Move> moves)
    {
        ArgumentNullException.ThrowIfNull(moves);
        return new SolverResult(SolverStatus.Solved, Array.AsReadOnly(moves.ToArray()));
    }

    public static SolverResult Unsolvable() =>
        new(SolverStatus.Unsolvable, Array.Empty<Move>());
}
