using Hackathon;

//var grid = camera.GetBoard();

//bool[,] inputArray =
//{
//    { true, false, false },
//    { false, true, false },
//    { false, false, false },
//};

//Algorithmus.Pos2D output = alg.GetBestPosition(grid);
//Console.WriteLine(output.Row + " " + output.Col);


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddCors();
var app = builder.Build();
app.UseCors(x => x
         .AllowAnyMethod()
         .AllowAnyHeader()
         .SetIsOriginAllowed(origin => true)
         .AllowCredentials());
var game = new Game();
game.StartGame(app.Lifetime.ApplicationStopping);

bool[,] testGrid = new bool[3, 3];
testGrid[0, 0] = true;
testGrid[0, 2] = true;

Algorithmus.Pos2D best = Algorithmus.VisualizeBestPosition(testGrid, delayMs: 50);
return;

// 2D Grid zurückgeben
app.MapGet("/api/grid", () =>
{
    try
    {
        var grid = game.GetGrid();

        return Results.Ok(ToJaggedGrid(grid));
    }
    catch (CameraUnavailableException ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 503);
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

app.MapPost("/api/grid/reset", () =>
{
    game.ResetGrid();
    return Results.NoContent();
});

app.MapGet("/api/roboErrors/stream", async (
    HttpContext context,
    CancellationToken ct) =>
{
    context.Response.Headers.ContentType = "text/event-stream";
    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

    while (await timer.WaitForNextTickAsync(ct))
    {
        var robotStatus = game.GetRobotStatus();

        if (robotStatus.Bolt_Sensor_Error)
        {
            await context.Response.WriteAsync(
                "event: backend-error\ndata: {\"Fehler\":\"Bolt Sensor abgesteckt\"}\n\n", ct);
            await context.Response.Body.FlushAsync(ct);
        }

        if (robotStatus.Component_Sensor_Error)
        {
            await context.Response.WriteAsync(
                "event: backend-error\ndata: {\"Fehler\":\"Component Sensor abgesteckt\"}\n\n", ct);
            await context.Response.Body.FlushAsync(ct); 
        }
    }

    return Results.Empty;
});

app.MapGet("/api/makeMove", () =>
{
    try
    {
        game.MakePerfectMove();

        return Results.Ok();
    }
    catch (ArgumentException ex)
    {
        // HTTP 400
        return Results.BadRequest(new { Fehler = ex.Message });
    }
    catch (CameraUnavailableException ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 503);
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

app.MapGet("/api/makeCustomMove", (int row, int col) =>
{
    try
    {
        var newGrid = game.MakeCustomMove(new Algorithmus.Pos2D(row, col));

        return Results.Ok(ToJaggedGrid(newGrid));
    }
    catch (ArgumentException ex)
    {
        // HTTP 400
        return Results.BadRequest(new { Fehler = ex.Message });
    }
    catch (CameraUnavailableException ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 503);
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

app.MapOpenApi("/swagger/{documentName}/swagger.json");
app.Run("http://localhost:5000");

static bool[][] ToJaggedGrid(bool[,] grid)
{
    return Enumerable.Range(0, grid.GetLength(0))
        .Select(row => Enumerable.Range(0, grid.GetLength(1))
            .Select(col => grid[row, col])
            .ToArray())
        .ToArray();
}
