namespace Hackathon;

public class Algorithmus
{
    public struct Pos2D(int row, int col)
    {
        public int Row { get; set; } = row;
        public int Col { get; set; } = col;
    }

    private bool[,] validMoves = new bool[3, 3]; 

    private int getAmountMoves(bool[,] grid)
    {
        int count = 0;
        foreach (bool field in grid)
        {
            if (field) count++;
        }

        return count;
    }

    private bool isTileOccupied(bool[,] grid, Pos2D tile)
    {
        return grid[tile.Row, tile.Col];
    }

    private bool is3Row(bool[,] grid, Pos2D newMove)
    {
        grid[newMove.Row, newMove.Col] = true;
    }
    
    public Pos2D getBestPosition(bool[,] grid)
    {
        int moves = getAmountMoves(grid);
        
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
        
        
    }
}