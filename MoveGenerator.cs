namespace dKlotski_cli;

internal readonly record struct Successor(State State, Move Move);

internal sealed class MoveGenerator
{
    private readonly Board _board;
    private readonly ZobristHash _hasher;

    public MoveGenerator(Board board, ZobristHash hasher)
    {
        _board = board ?? throw new ArgumentNullException(nameof(board));
        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
    }

    public IEnumerable<Successor> Generate(State state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.BlockCount != _board.BlockCount)
            throw new ArgumentException("State block count does not match the board.", nameof(state));

        var occupancy = BuildOccupancy(state);

        for (var blockIndex = 0; blockIndex < _board.BlockCount; blockIndex++)
        {
            var block = _board.GetBlock(blockIndex);
            var oldPosition = state.GetPosition(blockIndex);
            var (x, y) = _board.ToCoordinates(oldPosition);

            if (CanMoveLeft(block, x, y, occupancy))
                yield return CreateSuccessor(state, blockIndex, x, y, x - 1, y);

            if (CanMoveRight(block, x, y, occupancy))
                yield return CreateSuccessor(state, blockIndex, x, y, x + 1, y);

            if (CanMoveUp(block, x, y, occupancy))
                yield return CreateSuccessor(state, blockIndex, x, y, x, y - 1);

            if (CanMoveDown(block, x, y, occupancy))
                yield return CreateSuccessor(state, blockIndex, x, y, x, y + 1);
        }
    }

    private BitBoard BuildOccupancy(State state)
    {
        var occupancy = new BitBoard(_board.CellCount);

        for (var blockIndex = 0; blockIndex < _board.BlockCount; blockIndex++)
        {
            var block = _board.GetBlock(blockIndex);
            var (x, y) = _board.ToCoordinates(state.GetPosition(blockIndex));

            for (var cellY = y; cellY < y + block.Height; cellY++)
            {
                for (var cellX = x; cellX < x + block.Width; cellX++)
                    occupancy.Set(_board.ToPosition(cellX, cellY));
            }
        }

        return occupancy;
    }

    private bool CanMoveLeft(BlockInfo block, int x, int y, BitBoard occupancy)
    {
        if (x == 0)
            return false;

        for (var cellY = y; cellY < y + block.Height; cellY++)
        {
            if (occupancy.IsSet(_board.ToPosition(x - 1, cellY)))
                return false;
        }

        return true;
    }

    private bool CanMoveRight(BlockInfo block, int x, int y, BitBoard occupancy)
    {
        var enteringX = x + block.Width;
        if (enteringX >= _board.Width)
            return false;

        for (var cellY = y; cellY < y + block.Height; cellY++)
        {
            if (occupancy.IsSet(_board.ToPosition(enteringX, cellY)))
                return false;
        }

        return true;
    }

    private bool CanMoveUp(BlockInfo block, int x, int y, BitBoard occupancy)
    {
        if (y == 0)
            return false;

        for (var cellX = x; cellX < x + block.Width; cellX++)
        {
            if (occupancy.IsSet(_board.ToPosition(cellX, y - 1)))
                return false;
        }

        return true;
    }

    private bool CanMoveDown(BlockInfo block, int x, int y, BitBoard occupancy)
    {
        var enteringY = y + block.Height;
        if (enteringY >= _board.Height)
            return false;

        for (var cellX = x; cellX < x + block.Width; cellX++)
        {
            if (occupancy.IsSet(_board.ToPosition(cellX, enteringY)))
                return false;
        }

        return true;
    }

    private Successor CreateSuccessor(
        State state,
        int blockIndex,
        int fromX,
        int fromY,
        int toX,
        int toY)
    {
        var block = _board.GetBlock(blockIndex);
        var child = state.Move(blockIndex, _board.ToPosition(toX, toY), _hasher);
        var move = new Move(block.Id, fromX, fromY, toX, toY);
        return new Successor(child, move);
    }
}
