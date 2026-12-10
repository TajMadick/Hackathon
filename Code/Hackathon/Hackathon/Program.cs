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
    return game.TryResetGrid()
        ? Results.NoContent()
        : Results.Conflict(new { Fehler = "A robot move is already in progress." });
});

app.MapGet("/api/roboErrors", (HttpResponse response) =>
{
    response.Headers.CacheControl = "no-store";
    var status = game.GetRobotStatus();
    var errors = new List<string>(2);
    if (status.BoltError is { } boltError) errors.Add(boltError);
    if (status.Component_Sensor_Error) errors.Add("Component Sensor abgesteckt");
    return errors;
});

app.MapGet("/api/makeMove", () =>
{
    try
    {
        game.MakeMove();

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
        game.MakeMove(new Algorithmus.Pos2D(row, col));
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
