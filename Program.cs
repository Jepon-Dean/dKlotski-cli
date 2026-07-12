using System.Globalization;

namespace dKlotski_cli;

internal static class Program
{
    private const int SolvedExitCode = 0;
    private const int UnsolvableExitCode = 1;
    private const int InvalidInputExitCode = 2;

    private static int Main()
    {
        try
        {
            string input = Console.In.ReadToEnd();
            TokenReader reader = new TokenReader(input);
            int boardWidth = reader.ReadInt("boardWidth");
            int boardHeight = reader.ReadInt("boardHeight");
            int blockCount = reader.ReadInt("blockCount");
            
            if (blockCount <= 0)
                throw new FormatException("blockCount must be positive.");

            BlockInfo[] blocks = new BlockInfo[blockCount];
            (int X,int Y)[] positions = new (int X, int Y)[blockCount];

            for (int i = 0; i < blockCount; i++)
            {
                int id = reader.ReadInt($"block[{i}].id");
                int x = reader.ReadInt($"block[{i}].posX");
                int y = reader.ReadInt($"block[{i}].posY");
                int width = reader.ReadInt($"block[{i}].width");
                int height = reader.ReadInt($"block[{i}].height");
                blocks[i] = new BlockInfo(id, width, height);
                positions[i] = (x, y);
            }

            int targetBlockId = reader.ReadInt("targetBlockId");
            int targetX = reader.ReadInt("targetX");
            int targetY = reader.ReadInt("targetY");
            reader.EnsureEnd();

            Board board = new Board(boardWidth, boardHeight, blocks, positions);
            SolverResult result = new AStarSolver().Solve(board, targetBlockId, targetX, targetY);

            if (!result.IsSolved)
            {
                Console.WriteLine("UNSOLVABLE");
                return UnsolvableExitCode;
            }

            Console.WriteLine($"SOLVED {result.StepCount}");
            foreach (var move in result.Moves)
            {
                Console.WriteLine(
                    $"{move.BlockId} {move.FromX} {move.FromY} {move.ToX} {move.ToY}");
            }
            return SolvedExitCode;
        }
        catch (Exception exception) when (
            exception is FormatException or
            ArgumentException or
            OverflowException)
        {
            Console.Error.WriteLine($"ERROR: {exception.Message}");
            return InvalidInputExitCode;
        }
    }

    private sealed class TokenReader
    {
        private readonly string[] _tokens;
        private int _index;

        public TokenReader(string input)
        {
            _tokens = input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        }

        public int ReadInt(string fieldName)
        {
            if (_index >= _tokens.Length)
                throw new FormatException($"Missing value for {fieldName}.");

            var token = _tokens[_index++];
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                throw new FormatException($"Invalid integer for {fieldName}: '{token}'.");

            return value;
        }

        public void EnsureEnd()
        {
            if (_index < _tokens.Length)
                throw new FormatException($"Unexpected extra input: '{_tokens[_index]}'.");
        }
    }
}
