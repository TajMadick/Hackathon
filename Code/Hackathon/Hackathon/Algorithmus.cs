namespace Hackathon;

public class Algorithmus
{
    public struct Pos2D(int row, int col)
    {
        public int Row { get; set; } = row;
        public int Col { get; set; } = col;
    }

    private bool[,] validMoves = new bool[3, 3];

    private int GetAmountPieces(bool[,] grid)
    {
        int count = 0;
        foreach (bool field in grid)
        {
            if (field) count++;
        }

        return count;
    }

    private bool IsTileOccupied(bool[,] grid, Pos2D tile)
    {
        return grid[tile.Row, tile.Col];
    }

    private bool IsSafeMove(bool[,] grid, Pos2D move)
    {
        if (IsTileOccupied(grid, move)) return false;

        grid[move.Row, move.Col] = true;
        bool lost = HasLost(grid);
        grid[move.Row, move.Col] = false;
        return !lost;
    }

    bool HasLost(bool[,] grid)
    {
        for (int i = 0; i < 3; i++)
        {
            if (grid[i, 0] && grid[i, 1] && grid[i, 2])
                return true;

            if (grid[0, i] && grid[1, i] && grid[2, i])
                return true;
        }

        return (grid[0, 0] && grid[1, 1] && grid[2, 2])
               || (grid[0, 2] && grid[1, 1] && grid[2, 0]);
    }

    int Minimax(bool[,] grid, bool ourMove)
    {
        // wenn ourMove war der letzte Move bei dem er verkackt hat sein Move
        if (HasLost(grid)) return ourMove ? 1 : -1;

        if (ourMove)
        {
            int bestScore = -99999;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (IsTileOccupied(grid, new Pos2D(row, col))) continue;
                    grid[row, col] = true;
                    int score = Minimax(grid, false);
                    grid[row, col] = false;
                    bestScore = Math.Max(bestScore, score);
                }
            }

            return bestScore;
        }
        else
        {
            int bestScore = 99999;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (IsTileOccupied(grid, new Pos2D(row, col))) continue;
                    grid[row, col] = true;
                    int score = Minimax(grid, true);
                    grid[row, col] = false;
                    bestScore = Math.Min(bestScore, score);
                }
            }

            return bestScore;
        }
    }

    public Pos2D GetBestPosition(bool[,] grid)
    {
        int piecesPlaced = GetAmountPieces(grid);

        // erster Zug immer in Mitte
        if (piecesPlaced == 0)
        {
            return new Pos2D (1,1);
        }

        // zweiter Zug
        if (piecesPlaced == 1 && !grid[1, 1])
        {
            return new Pos2D(1, 1);
        }

        int bestScore = -99999;
        Pos2D? bestMove = null;
        Pos2D? backupMove = null;

        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                Pos2D tile = new Pos2D(row, col);

                // dürfen wir nicht setzen
                if (IsTileOccupied(grid, tile)) continue;
                else backupMove = tile;

                // ist nicht Safe
                if (!IsSafeMove(grid, tile)) continue;

                grid[row, col] = true;
                // false da wir gerade gesetzt haben
                int score = Minimax(grid, false);
                grid[row, col] = false;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = tile;
                }
            }
        }

        return bestMove ?? backupMove ?? new Pos2D(-1,-1);
    }
}

/*
namespace Hackathon;

public class Algorithmus
{
    
    public static (int Row, int Col) GetBestMove(bool[,] board)
    {
        bool HasLost()
        {
            for (int i = 0; i < 3; i++)
            {
                if (board[i, 0] && board[i, 1] && board[i, 2])
                    return true;

                if (board[0, i] && board[1, i] && board[2, i])
                    return true;
            }

            return (board[0, 0] && board[1, 1] && board[2, 2])
                   || (board[0, 2] && board[1, 1] && board[2, 0]);
        }

        int Minimax(bool myTurn, int depth)
        {
            if (HasLost())
                return myTurn ? 10 - depth : depth - 10;

            int best = myTurn ? int.MinValue : int.MaxValue;

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    if (board[r, c])
                        continue;

                    board[r, c] = true;
                    int score = Minimax(!myTurn, depth + 1);
                    board[r, c] = false;

                    best = myTurn
                        ? Math.Max(best, score)
                        : Math.Min(best, score);
                }
            }

            return best;
        }

        if (HasLost())
            return (-1, -1);

        int bestScore = int.MinValue;
        (int Row, int Col) bestMove = (-1, -1);

        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                if (board[r, c])
                    continue;

                board[r, c] = true;
                int score = Minimax(false, 1);
                board[r, c] = false;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = (r, c);
                }
            }
        }

        return bestMove;
    }
}
*/
