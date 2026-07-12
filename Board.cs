namespace dKlotski_cli;

internal sealed class Board
{
    private readonly BlockInfo[] _blocks;
    private readonly int[] _initialPositions;
    private readonly Dictionary<int, int> _indexById;

    public int Width { get; }
    public int Height { get; }
    public int CellCount { get; }
    public int BlockCount => _blocks.Length;

    public Board(
        int width,
        int height,
        IEnumerable<BlockInfo> blocks,
        IEnumerable<(int X, int Y)> initialTopLefts)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Board width must be positive.");

        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Board height must be positive.");

        ArgumentNullException.ThrowIfNull(blocks);
        ArgumentNullException.ThrowIfNull(initialTopLefts);

        Width = width;
        Height = height;
        CellCount = checked(width * height);
        _blocks = blocks.ToArray();
        var topLefts = initialTopLefts.ToArray();

        if (_blocks.Length == 0)
            throw new ArgumentException("At least one block is required.", nameof(blocks));

        if (_blocks.Length != topLefts.Length)
            throw new ArgumentException("The block and position counts must match.");

        _initialPositions = new int[_blocks.Length];
        _indexById = new Dictionary<int, int>(_blocks.Length);
        var occupancy = new BitBoard(CellCount);
        var ownerByCell = new int[CellCount];
        Array.Fill(ownerByCell, -1);

        for (var blockIndex = 0; blockIndex < _blocks.Length; blockIndex++)
        {
            var block = _blocks[blockIndex]
                ?? throw new ArgumentException($"Block at index {blockIndex} is null.", nameof(blocks));

            if (!_indexById.TryAdd(block.Id, blockIndex))
                throw new ArgumentException($"Duplicate block ID: {block.Id}.", nameof(blocks));

            var (x, y) = topLefts[blockIndex];
            if (!Fits(block, x, y))
                throw new ArgumentException(
                    $"Block {block.Id} at ({x},{y}) with size {block.Width}x{block.Height} is outside the board.",
                    nameof(initialTopLefts));

            _initialPositions[blockIndex] = ToPositionUnchecked(x, y);

            for (var cellY = y; cellY < y + block.Height; cellY++)
            {
                for (var cellX = x; cellX < x + block.Width; cellX++)
                {
                    var cell = ToPositionUnchecked(cellX, cellY);
                    if (occupancy.IsSet(cell))
                    {
                        var otherId = _blocks[ownerByCell[cell]].Id;
                        throw new ArgumentException(
                            $"Blocks {otherId} and {block.Id} overlap at ({cellX},{cellY}).",
                            nameof(initialTopLefts));
                    }

                    occupancy.Set(cell);
                    ownerByCell[cell] = blockIndex;
                }
            }
        }
    }

    public BlockInfo GetBlock(int blockIndex) => _blocks[blockIndex];
    public int GetInitialPosition(int blockIndex) => _initialPositions[blockIndex];
    public bool TryGetBlockIndex(int blockId, out int blockIndex) =>
        _indexById.TryGetValue(blockId, out blockIndex);
    public int ToPosition(int x, int y)
    {
        if (!IsCellInside(x, y))
            throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x},{y}) is outside the board.");

        return ToPositionUnchecked(x, y);
    }
    public (int X, int Y) ToCoordinates(int position)
    {
        if ((uint)position >= (uint)CellCount)
            throw new ArgumentOutOfRangeException(nameof(position));

        return (position % Width, position / Width);
    }
    public bool IsCellInside(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height;
    public bool Fits(BlockInfo block, int topLeftX, int topLeftY)
    {
        ArgumentNullException.ThrowIfNull(block);

        return topLeftX >= 0 &&
               topLeftY >= 0 &&
               block.Width <= Width &&
               block.Height <= Height &&
               topLeftX <= Width - block.Width &&
               topLeftY <= Height - block.Height;
    }
    private int ToPositionUnchecked(int x, int y) => y * Width + x;
}
