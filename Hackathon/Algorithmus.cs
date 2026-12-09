namespace Hackathon;

public class Algorithmus
{
    public struct Pos2D(int row, int col)
    {
        public int Row { get; set; } = row;
        public int Col { get; set; } = col;
    }

    private bool[,] validMoves = new bool[3, 3]; 

    private int GetAmountMoves(bool[,] grid)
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
    
    public Pos2D GetBestPosition(bool[,] grid)
    {
        int moves = GetAmountMoves(grid);
        
        // erster Zug immer in Mitte
        if (moves == 0)
        {
            return new Pos2D (1,1);
        }
        
        // zweiter Zug
        if (moves == 1 && !grid[1, 1])
        {
            return new Pos2D(1, 1);
        }

        Pos2D? fallbackMove = null;
        Pos2D? safeMove = null;
        
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                Pos2D tile = new Pos2D(row, col);
                if (!IsTileOccupied(grid, tile)) fallbackMove = tile;
                if (IsSafeMove(grid, tile)) safeMove = tile;
            }
        }

        return safeMove ?? fallbackMove ?? new Pos2D(-1, -1);
    }
}