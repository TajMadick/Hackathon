using System;
using Hackathon;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var game = new Game();

// 2D Grid zurückgeben
app.MapGet("/api/grid", () => Results.Ok());

app.MapGet("/api/makeMove", () =>
{
    try
    {
        game.MakePerfectMove();

        return Results.Ok(new { Status = "Fertig" });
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

bool[,] inputArray =
{
    { true, false, false },
    { false, true, false },
    { false, false, false },
};
Algorithmus.Pos2D output = Algorithmus.GetBestPosition(inputArray);
Console.WriteLine(output.Row + " " + output.Col);

class Game
{
    public bool[,] MakePerfectMove()
    {
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        bool[,] kameraGrid = kamera.getGrid();
        // Algorithmus soll ArgumentException werfen wenn es keine Möglichkeit mehr gibt
        Algorithmus.Pos2D perfectMove = Algorithmus.GetBestPosition(kameraGrid);
        // Arm sollte InvalidOperationException machen wenn Hardware ned geht
        Arm.Armlogik(perfectMove);
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return kamera.getGrid();
    }
   
}