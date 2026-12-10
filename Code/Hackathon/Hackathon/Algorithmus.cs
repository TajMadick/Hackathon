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
            return new Pos2D(1, 1);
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

    private static void AlgoRec(ref int wins, ref int losses, ref int possibleOutcomes, bool ourMove, bool[,] grid)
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
        bool[,] grid = new bool[3, 3];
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
// Gemini Code Visualisierung
public static Pos2D VisualizeBestPosition(bool[,] grid, int delayMs = 120)
{
    bool[,] startGrid = (bool[,])grid.Clone();
    int?[,] scores = new int?[3, 3];
    int[,] simMove = new int[3, 3]; // 0 = frei, 1 = wir, -1 = Gegner

    try { Console.Clear(); } catch { }

    int bestScore = -99999;
    Pos2D? bestMove = null;
    Pos2D? backupMove = null;

    for (int row = 0; row < 3; row++)
    {
        for (int col = 0; col < 3; col++)
        {
            Pos2D tile = new Pos2D(row, col);
            if (IsTileOccupied(grid, tile)) continue;
            backupMove = tile;

            if (!IsSafeMove(grid, tile))
            {
                simMove[row, col] = 1;
                scores[row, col] = -1;
                DrawGrids(startGrid, scores, simMove, activeRoot: tile, finalBest: null, delayMs);
                simMove[row, col] = 0;
                continue;
            }

            grid[row, col] = true;
            simMove[row, col] = 1;
            DrawGrids(startGrid, scores, simMove, activeRoot: tile, finalBest: null, delayMs);

            int score = MinimaxVisualOnly(grid, startGrid, scores, simMove, ourMove: false, activeRoot: tile, delayMs);

            grid[row, col] = false;
            simMove[row, col] = 0;
            scores[row, col] = score;

            DrawGrids(startGrid, scores, simMove, activeRoot: null, finalBest: null, delayMs);

            if (score > bestScore)
            {
                bestScore = score;
                bestMove = tile;
            }
        }
    }

    Pos2D chosen = bestMove ?? backupMove ?? throw new ArgumentException("Es gibt keine Züge mehr");
    simMove[chosen.Row, chosen.Col] = 1;
    DrawGrids(startGrid, scores, simMove, activeRoot: null, finalBest: chosen, delayMs: 0);
    return chosen;
}

private static int MinimaxVisualOnly(
    bool[,] grid,
    bool[,] startGrid,
    int?[,] scores,
    int[,] simMove,
    bool ourMove,
    Pos2D activeRoot,
    int delayMs)
{
    if (HasLost(grid))
    {
        return ourMove ? 1 : -1;
    }

    int bestScore = ourMove ? -99999 : 99999;

    for (int row = 0; row < 3; row++)
    {
        for (int col = 0; col < 3; col++)
        {
            if (IsTileOccupied(grid, new Pos2D(row, col))) continue;

            grid[row, col] = true;
            simMove[row, col] = ourMove ? 1 : -1;
            DrawGrids(startGrid, scores, simMove, activeRoot, finalBest: null, delayMs);

            int score = MinimaxVisualOnly(grid, startGrid, scores, simMove, !ourMove, activeRoot, delayMs);

            grid[row, col] = false;
            simMove[row, col] = 0;
            bestScore = ourMove ? Math.Max(bestScore, score) : Math.Min(bestScore, score);
        }
    }

    return bestScore;
}

private static void DrawGrids(
    bool[,] startGrid,
    int?[,] scores,
    int[,] simMove,
    Pos2D? activeRoot,
    Pos2D? finalBest,
    int delayMs)
{
    try { Console.SetCursorPosition(0, 0); } catch { }
    Console.Write("\x1b[H");

    string border = "+-----+-----+-----+";

    // 1. Oberes Grid: Scores + aktuelles Wurzelfeld farbig
    Console.WriteLine(border);
    for (int r = 0; r < 3; r++)
    {
        Console.Write("|");
        for (int c = 0; c < 3; c++)
        {
            bool isActive = activeRoot.HasValue && activeRoot.Value.Row == r && activeRoot.Value.Col == c;
            bool isWinner = finalBest.HasValue && finalBest.Value.Row == r && finalBest.Value.Col == c;

            if (isWinner)
            {
                PrintCell("  X  ", ConsoleColor.Green);
            }
            else if (startGrid[r, c])
            {
                PrintCell("  X  ", ConsoleColor.White);
            }
            else
            {
                string val = scores[r, c] switch
                {
                    > 0 => " +1  ",
                    < 0 => " -1  ",
                    _ => "  0  "
                };

                if (isActive)
                {
                    PrintCell(val, ConsoleColor.White, ConsoleColor.DarkCyan);
                }
                else
                {
                    ConsoleColor fg = scores[r, c] switch
                    {
                        > 0 => ConsoleColor.Green,
                        < 0 => ConsoleColor.Red,
                        _ => ConsoleColor.DarkGray
                    };
                    PrintCell(val, fg);
                }
            }
            Console.Write("|");
        }
        Console.WriteLine();
        Console.WriteLine(border);
    }

    Console.WriteLine();

    // 2. Unteres Grid: Aktuell durchprobierte Felder im Suchbaum
    Console.WriteLine(border);
    for (int r = 0; r < 3; r++)
    {
        Console.Write("|");
        for (int c = 0; c < 3; c++)
        {
            bool isWinner = finalBest.HasValue && finalBest.Value.Row == r && finalBest.Value.Col == c;

            if (isWinner)
            {
                PrintCell("  X  ", ConsoleColor.Green);
            }
            else if (startGrid[r, c])
            {
                PrintCell("  X  ", ConsoleColor.White);
            }
            else if (simMove[r, c] == 1)
            {
                PrintCell("  X  ", ConsoleColor.Cyan);
            }
            else if (simMove[r, c] == -1)
            {
                PrintCell("  X  ", ConsoleColor.Yellow);
            }
            else
            {
                PrintCell("  .  ", ConsoleColor.DarkGray);
            }
            Console.Write("|");
        }
        Console.WriteLine();
        Console.WriteLine(border);
    }

    if (delayMs > 0) System.Threading.Thread.Sleep(delayMs);
}

private static void PrintCell(string text, ConsoleColor fg, ConsoleColor? bg = null)
{
    ConsoleColor prevFg = Console.ForegroundColor;
    ConsoleColor prevBg = Console.BackgroundColor;

    Console.ForegroundColor = fg;
    if (bg.HasValue) Console.BackgroundColor = bg.Value;

    Console.Write(text);

    Console.ForegroundColor = prevFg;
    Console.BackgroundColor = prevBg;
}
}