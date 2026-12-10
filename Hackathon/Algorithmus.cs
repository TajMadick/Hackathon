using System;

namespace Hackathon;

/*
 * Class of the "Schauer" Algorithm
 * 
 * Just Schauer and God know what's happening
*/

public static class Algorithmus
{
    public struct Pos2D(int row, int col)
    {
        public int Row { get; set; } = row;
        public int Col { get; set; } = col;

        public bool InvalidPos()
        {
            return this.Row < 0 || this.Col < 0 || this.Col > 2 || this.Row > 2;
        }
    }

    private static int GetAmountPieces(bool[,] grid)
    {
        int count = 0;
        foreach (bool field in grid)
        {
            if (field) count++;
        }

        return count;
    }

    private static bool IsTileOccupied(bool[,] grid, Pos2D tile)
    {
        return grid[tile.Row, tile.Col];
    }

    private static bool IsSafeMove(bool[,] grid, Pos2D move)
    {
        if (IsTileOccupied(grid, move)) return false;

        grid[move.Row, move.Col] = true;
        bool lost = HasLost(grid);
        grid[move.Row, move.Col] = false;
        return !lost;
    }

    static bool HasLost(bool[,] grid)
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

    static int Minimax(bool[,] grid, bool ourMove)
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

    public static Pos2D GetBestPosition(bool[,] grid)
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

        return bestMove ?? backupMove ?? throw new ArgumentException("Es gibt keine Züge mehr");
    }

    private static void AlgoRec(ref int wins, ref int losses, ref int possibleOutcomes, bool ourMove, bool [,] grid)
    {
        if (HasLost(grid))
        {
            if (ourMove) wins++;
            else losses++;
            possibleOutcomes++;
            return;
        }
        
        if (ourMove)
        {
            Pos2D move = GetBestPosition(grid);
            grid[move.Row, move.Col] = true;
            AlgoRec(ref wins, ref losses, ref possibleOutcomes, false, grid);
            grid[move.Row, move.Col] = false;
        }
        else
        {
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (!IsTileOccupied(grid, new Pos2D(row, col)))
                    {
                        grid[row, col] = true;
                        AlgoRec(ref wins, ref losses, ref possibleOutcomes, true, grid);
                        grid[row, col] = false;
                    }
                }
            }
        }
    }
    
    public static void TestAlgorithm()
    {
        bool ourMove = true;
        bool[,] grid = new bool[3,3];
        int possibleOutcomes = 0;
        int wins = 0;
        int losses = 0;
        
        // Wir starten
        AlgoRec(ref wins, ref losses, ref possibleOutcomes, ourMove, grid);
        Console.WriteLine("Wenn wir starten:");
        Console.WriteLine("Alle Möglichen Züge: " + possibleOutcomes);
        Console.WriteLine("Losses: " + losses);
        Console.WriteLine("Wins: " + wins);

        // Gegner startet und setzt Mitte
        possibleOutcomes = 0;
        wins = 0;
        losses = 0;
        grid = new bool[3, 3];
        grid[1, 1] = true;
        ourMove = true;

        AlgoRec(ref wins, ref losses, ref possibleOutcomes, ourMove, grid);
        Console.WriteLine("Wenn Gegner startet und Mitte setzt");
        Console.WriteLine("Alle Möglichen Züge: " + possibleOutcomes);
        Console.WriteLine("Losses: " + losses);
        Console.WriteLine("Wins: " + wins);

        // Gegner startet und setzt nicht Mitte
        possibleOutcomes = 0;
        wins = 0;
        losses = 0;
        grid = new bool[3, 3];
        grid[0, 0] = true;
        ourMove = true;

        AlgoRec(ref wins, ref losses, ref possibleOutcomes, ourMove, grid);
        Console.WriteLine("Wenn Gegner startet und nicht Mitte setzt");
        Console.WriteLine("Alle Möglichen Züge: " + possibleOutcomes);
        Console.WriteLine("Losses: " + losses);
        Console.WriteLine("Wins: " + wins);
    }
}

