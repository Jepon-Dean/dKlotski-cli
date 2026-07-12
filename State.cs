namespace dKlotski_cli;

internal sealed class State : IEquatable<State>
{
    private readonly int[] _positions;

    public int BlockCount => _positions.Length;
    public ulong Hash64 { get; }

    private State(int[] positions, ulong hash64)
    {
        _positions = positions;
        Hash64 = hash64;
    }

    public static State CreateInitial(Board board, ZobristHash hasher)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(hasher);

        int[] positions = new int[board.BlockCount];
        for (int i = 0; i < positions.Length; i++)
            positions[i] = board.GetInitialPosition(i);

        return new State(positions, hasher.Compute(positions));
    }

    public int GetPosition(int blockIndex) => _positions[blockIndex];

    public State Move(int blockIndex, int newPosition, ZobristHash hasher)
    {
        ArgumentNullException.ThrowIfNull(hasher);

        int[] positions = (int[])_positions.Clone();
        int oldPosition = positions[blockIndex];
        positions[blockIndex] = newPosition;
        ulong hash = hasher.Update(Hash64, blockIndex, oldPosition, newPosition);
        return new State(positions, hash);
    }

    public bool Equals(State? other)
    {
        if (ReferenceEquals(this, other))
            return true;

        if (other is null || Hash64 != other.Hash64 || _positions.Length != other._positions.Length)
            return false;

        return _positions.AsSpan().SequenceEqual(other._positions);
    }

    public override bool Equals(object? obj) => obj is State other && Equals(other);

    public override int GetHashCode() => unchecked((int)(Hash64 ^ (Hash64 >> 32)));
}
