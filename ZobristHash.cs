namespace dKlotski_cli;

internal sealed class ZobristHash
{
    private const ulong Seed = 0xA0761D6478BD642FUL;

    public ulong Compute(ReadOnlySpan<int> positions)
    {
        var hash = 0UL;
        for (var blockIndex = 0; blockIndex < positions.Length; blockIndex++)
            hash ^= Key(blockIndex, positions[blockIndex]);

        return hash;
    }

    public ulong Update(ulong currentHash, int blockIndex, int oldPosition, int newPosition) =>
        currentHash ^ Key(blockIndex, oldPosition) ^ Key(blockIndex, newPosition);

    private static ulong Key(int blockIndex, int position)
    {
        var value = Seed ^ ((ulong)(uint)blockIndex << 32) ^ (uint)position;
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
