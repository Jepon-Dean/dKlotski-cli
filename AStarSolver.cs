namespace dKlotski_cli;

internal sealed class AStarSolver
{
    private readonly record struct QueueEntry(State State, int G);
    private readonly record struct ParentLink(State Previous, Move Move);

    public SolverResult Solve(Board board, int selectedBlockId, int targetX, int targetY)
    {
        ArgumentNullException.ThrowIfNull(board);

        if (!board.TryGetBlockIndex(selectedBlockId, out int selectedBlockIndex))
            throw new ArgumentException($"Unknown target block ID: {selectedBlockId}.", nameof(selectedBlockId));

        BlockInfo selectedBlock = board.GetBlock(selectedBlockIndex);
        if (!board.Fits(selectedBlock, targetX, targetY))
        {
            throw new ArgumentException(
                $"Target ({targetX},{targetY}) cannot contain block {selectedBlockId} with size {selectedBlock.Width}x{selectedBlock.Height}.");
        }

        int targetPosition = board.ToPosition(targetX, targetY);
        ZobristHash hasher = new ZobristHash();
        State initialState = State.CreateInitial(board, hasher);

        if (initialState.GetPosition(selectedBlockIndex) == targetPosition)
            return SolverResult.Solved(Array.Empty<Move>());

        MoveGenerator moveGenerator = new MoveGenerator(board, hasher);
        var open = new PriorityQueue<QueueEntry, (int F, int H, long Sequence)>();
        var gScore = new Dictionary<State, int> { [initialState] = 0 };
        var parents = new Dictionary<State, ParentLink>();
        long sequence = 0L;
        int initialH = Heuristic(board, initialState, selectedBlockIndex, targetX, targetY);
        open.Enqueue(new QueueEntry(initialState, 0), (initialH, initialH, sequence++));

        while (open.TryDequeue(out var currentEntry, out _))
        {
            if (!gScore.TryGetValue(currentEntry.State, out var currentBestG) ||
                currentEntry.G != currentBestG)
                continue;

            if (currentEntry.State.GetPosition(selectedBlockIndex) == targetPosition)
                return ReconstructPath(currentEntry.State, parents);

            foreach (var successor in moveGenerator.Generate(currentEntry.State))
            {
                int tentativeG = checked(currentBestG + 1);
                if (gScore.TryGetValue(successor.State, out var knownG) && tentativeG >= knownG)
                    continue;

                gScore[successor.State] = tentativeG;
                parents[successor.State] = new ParentLink(currentEntry.State, successor.Move);
                int h = Heuristic(board, successor.State, selectedBlockIndex, targetX, targetY);
                open.Enqueue(
                    new QueueEntry(successor.State, tentativeG),
                    (checked(tentativeG + h), h, sequence++));
            }
        }

        return SolverResult.Unsolvable();
    }

    private static int Heuristic(
        Board board,
        State state,
        int selectedBlockIndex,
        int targetX,
        int targetY)
    {
        (int x, int y) = board.ToCoordinates(state.GetPosition(selectedBlockIndex));
        return Math.Abs(x - targetX) + Math.Abs(y - targetY);
    }

    private static SolverResult ReconstructPath(
        State goal,
        IReadOnlyDictionary<State, ParentLink> parents)
    {
        List<Move> moves = new List<Move>();
        State current = goal;

        while (parents.TryGetValue(current, out ParentLink parent))
        {
            moves.Add(parent.Move);
            current = parent.Previous;
        }

        moves.Reverse();
        return SolverResult.Solved(moves);
    }
}
