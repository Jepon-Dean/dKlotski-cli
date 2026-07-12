namespace dKlotski_cli;

internal sealed class BlockInfo
{
    public int Id { get; }
    public int Width { get; }
    public int Height { get; }
    public int Area => checked(Width * Height);

    public BlockInfo(int id, int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), "Block width must be positive.");

        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Block height must be positive.");

        Id = id;
        Width = width;
        Height = height;
    }

    public override string ToString() => $"Block {Id} ({Width}x{Height})";
}
