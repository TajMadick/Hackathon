namespace Hackathon;

class Game
{
    private readonly Robot _robot;
    private readonly Camera _camera;
    private readonly object _gridLock = new();
    private bool[,]? _grid;
    private readonly object _captureLock = new();
    private readonly SemaphoreSlim _turn = new(1, 1);
    private string? _cameraError = "Waiting for camera.";

    public Game()
    {
        _robot = new Robot();
        _camera = new Camera();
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
                CaptureGrid();
            }
            catch (CameraUnavailableException)
            {
                // CaptureGrid stores the fault for the HMI. Retry on the next poll.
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

    private bool[,] CaptureGrid()
    {
        lock (_captureLock)
        {
            try
            {
                var grid = _camera.GetGrid();
                if (grid.GetLength(0) != 3 || grid.GetLength(1) != 3)
                    throw new InvalidOperationException("Camera returned an invalid 3x3 grid.");

                lock (_gridLock)
                {
                    _grid = grid;
                    _cameraError = null;
                    return (bool[,])grid.Clone();
                }
            }
            catch (Exception ex)
            {
                lock (_gridLock)
                {
                    _cameraError = $"Camera unavailable: {ex.Message}";
                    throw new CameraUnavailableException(_cameraError);
                }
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

    public bool TryResetGrid()
    {
        if (!_turn.Wait(0)) return false;
        try
        {
            lock (_captureLock)
            lock (_gridLock)
                _grid = new bool[3, 3];
            return true;
        }
        finally
        {
            _turn.Release();
        }
    }

    public void MakeMove(Algorithmus.Pos2D? requested = null)
    {
        if (!_turn.Wait(0))
            throw new InvalidOperationException("A robot move is already in progress.");

        try
        {
            if (requested is { } cell && (cell.Row is < 0 or > 2 || cell.Col is < 0 or > 2))
                throw new ArgumentOutOfRangeException(nameof(requested), "Choose a cell on the board.");

            var grid = CaptureGrid();
            if (Algorithmus.HasLost(grid))
                throw new InvalidOperationException("The game has already ended.");

            var target = requested ?? Algorithmus.GetBestPosition(grid);
            if (grid[target.Row, target.Col])
                throw new InvalidOperationException("The selected cell is occupied.");

            _robot.MakeMove(target.Row, target.Col);
        }
        finally
        {
            _turn.Release();
        }
    }
}

internal sealed class CameraUnavailableException(string message) : InvalidOperationException(message);
