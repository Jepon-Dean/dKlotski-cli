namespace dKlotski_cli;

internal sealed class BitBoard
{
    private readonly ulong[] _words;

    public int CellCount { get; }

    public BitBoard(int cellCount)
    {
        if (cellCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellCount));

        CellCount = cellCount;
        _words = new ulong[checked((cellCount + 63) / 64)];
    }

    public void Clear() => Array.Clear(_words);

    public void Set(int cellIndex)
    {
        ValidateIndex(cellIndex);
        _words[cellIndex >> 6] |= 1UL << (cellIndex & 63);
    }

    public bool IsSet(int cellIndex)
    {
        ValidateIndex(cellIndex);
        return (_words[cellIndex >> 6] & (1UL << (cellIndex & 63))) != 0;
    }

    public bool IsClear(int cellIndex) => !IsSet(cellIndex);

    private void ValidateIndex(int cellIndex)
    {
        if ((uint)cellIndex >= (uint)CellCount)
            throw new ArgumentOutOfRangeException(nameof(cellIndex));
    }
}
