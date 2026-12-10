namespace Hackathon;

class Game
{
    private readonly Robot _robot;
    private readonly Camera _camera;
    private readonly object _gridLock = new();
    private bool[,]? _grid;
    private int _lastObservedBlockCount;
    private string? _cameraError = "Waiting for camera.";

    public Game()
    {
        _robot = new Robot();
        //_camera = new Camera();
    }
    
    public void StartGame(CancellationToken stoppingToken)
    {
        _ = Task.Run(() => MonitorCameraAsync(stoppingToken), stoppingToken);
    }

    private async Task MonitorCameraAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var grid = _camera.GetGrid();
                if (grid.GetLength(0) != 3 || grid.GetLength(1) != 3)
                    throw new InvalidOperationException("Camera returned an invalid 3x3 grid.");

                int blockCount = 0;
                foreach (bool cell in grid)
                    if (cell) blockCount++;

                lock (_gridLock)
                {
                    if (_grid is null || blockCount > _lastObservedBlockCount)
                        _grid = (bool[,])grid.Clone();
                    _lastObservedBlockCount = blockCount;
                    _cameraError = null;
                }
            }
            catch (Exception ex)
            {

                lock (_gridLock)
                {
                    _cameraError = $"Camera unavailable: {ex.Message}";
                }
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public Robot.Status GetRobotStatus()
    {
        return _robot.GetStatus();
    }

    public bool[,] GetGrid()
    {
        lock (_gridLock)
        {
            if (_cameraError is not null) throw new CameraUnavailableException(_cameraError);
            return (bool[,])(_grid ?? throw new CameraUnavailableException("Waiting for camera.")).Clone();
        }
    }

    public void ResetGrid()
    {
        lock (_gridLock)
        {
            _grid = new bool[3, 3];
        }
    }

    public bool[,] MakePerfectMove()
    {

        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        bool[,] kameraGrid = GetGrid();
        // Algorithmus soll ArgumentException werfen wenn es keine Möglichkeit mehr gibt
        var perfectMove = Algorithmus.GetBestPosition(kameraGrid);
        //// Arm sollte InvalidOperationException machen wenn Hardware ned geht
        _robot.MakeMove(perfectMove.Row, perfectMove.Col);
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return GetGrid();
    }

    public bool[,] MakeCustomMove(Algorithmus.Pos2D newMove)
    {
        // Arm sollte InvalidOperationException machen wenn Hardware ned geht
        _robot.MakeMove(newMove.Row, newMove.Col);
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return GetGrid();
    }
}

internal sealed class CameraUnavailableException(string message) : InvalidOperationException(message);
