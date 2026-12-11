namespace Hackathon;

class Game
{
    private readonly Robot _robot;
    private readonly Camera _camera;
    private readonly object _gridLock = new();
    private bool[,]? _grid;
    private int _lastObservedBlockCount;
    private List<Algorithmus.Pos2D> ourBlocksPlaced = new List<Algorithmus.Pos2D>();
    private string? _cameraError = "Waiting for camera.";

    public Game()
    {
        _robot = new Robot();
        _camera = new Camera();
        _robot.SetCameraError(true); // <-- HIER EINFÜGEN
    }
    
    public void StartGame(CancellationToken stoppingToken)
    {
        _ = Task.Run(() => MonitorCameraAsync(stoppingToken), stoppingToken);
    }

    public void VictoryDance()
    {
        _robot.VictoryDance();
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
                _robot.SetCameraError(false);
            }
            catch (Exception ex)
            {

                lock (_gridLock)
                {
                    _cameraError = $"Camera unavailable: {ex.Message}";
                }
                _robot.SetCameraError(true);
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

    public Robot.UIStatus GetRobotStatus()
    {
        return _robot.GetUIStatus();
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
            ourBlocksPlaced.Clear();
        }
    }

    public void MakePerfectMove()
    {
        bool[,] kameraGrid = GetGrid();
        var perfectMove = Algorithmus.GetBestPosition(kameraGrid);
        _robot.MakeMove(perfectMove.Row, perfectMove.Col);
        ourBlocksPlaced.Add(perfectMove);
    }

    public void MakeCustomMove(Algorithmus.Pos2D newMove)
    {
        _robot.MakeMove(newMove.Row, newMove.Col);
        ourBlocksPlaced.Add(newMove);
    }
}

internal sealed class CameraUnavailableException(string message) : InvalidOperationException(message);
