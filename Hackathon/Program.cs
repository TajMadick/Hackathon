using System;
using Hackathon;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

/*
 * Main Class of the Program
 * 
 * TODOs:
 * Proper Error Handling still missing
 * Fix API Endpoints
 * Maybe add a button to manually enter the play (in the UI if the cam fails)
 * Cleanup code
*/


var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var game = new Game();

// 2D Grid zurückgeben
app.MapGet("/api/grid", () =>
{
    try
    {
        var grid = game.GetGrid();

        return Results.Ok(grid);
    }
    catch (InvalidOperationException ex)
    {
        // HTTP 409
        return Results.Conflict(new { Fehler = ex.Message });
    }
    catch (Exception ex)
    {
        // HTTP 500
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }

});

app.MapGet("/api/makeMove", () =>
{
    try
    {
        var newGrid = game.MakePerfectMove();

        return Results.Ok(newGrid);
    }
    catch (ArgumentException ex)
    {
        // HTTP 400
        return Results.BadRequest(new { Fehler = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        // HTTP 409
        return Results.Conflict(new { Fehler = ex.Message });
    }
    catch (Exception ex)
    {
        // HTTP 500
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
});

app.MapGet("/api/makeMove/{row:int}/{col:int}", (int row, int col) =>
{
    try
    {
        var newGrid = game.MakeMove(new Algorithmus.Pos2D(row, col));

        return Results.Ok(newGrid);
    }
    catch (ArgumentException ex)
    {
        // HTTP 400
        return Results.BadRequest(new { Fehler = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        // HTTP 409
        return Results.Conflict(new { Fehler = ex.Message });
    }
    catch (Exception ex)
    {
        // HTTP 500
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
});
class Game
{
    private Robot _robot;
    public Game()
    {
        _robot = new Robot();
        // Algorithmus.TestAlgorithm();
    }
        
    public bool[,] GetGrid()
    {
        return new bool[1, 1];
        return kamera.getGrid();
    }

    public bool[,] MakePerfectMove()
    {
        return new bool[1, 1];
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        bool[,] kameraGrid = kamera.getGrid();

        // Algorithmus soll ArgumentException werfen wenn es keine Möglichkeit mehr gibt
        Algorithmus.Pos2D perfectMove = Algorithmus.GetBestPosition(kameraGrid);

        // Arm sollte InvalidOperationException machen wenn Hardware ned geht
        _robot.Armlogik(perfectMove);

        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return kamera.getGrid();
    }
   
    public bool[,] MakeMove(Algorithmus.Pos2D newMove)
    {
        return new bool[1, 1];
        // Arm sollte InvalidOperationException machen wenn Hardware ned geht
        _robot.Armlogik(newMove);

        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return kamera.getGrid();
    }
}