namespace Hackathon;

class Game
{
    private readonly Robot _robot;
    private readonly Camera _camera;
    private readonly Algorithmus _algo;
    private bool[,] _grid;

    private Thread _reload;

    public Game()
    {
        _robot = new Robot();
        _camera = new Camera();
        _algo = new Algorithmus();
    }

    public void StartGame()
    {
        _reload = new Thread(() => { 
            _grid = _camera.GetGrid();
            Thread.Sleep(500);
        });

        _reload.Start();
    }

    public bool[,] GetGrid() => _grid;

    public bool[,] MakePerfectMove()
    {

        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        bool[,] kameraGrid = _grid;
        // Algorithmus soll ArgumentException werfen wenn es keine Möglichkeit mehr gibt
        var perfectMove = _algo.GetBestPosition(kameraGrid);
        //// Arm sollte InvalidOperationException machen wenn Hardware ned geht
        //_robot.Armlogik(perfectMove);
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return _grid;
    }

    public bool[,] MakeCustomMove(Algorithmus.Pos2D newMove)
    {
        // Arm sollte InvalidOperationException machen wenn Hardware ned geht
        //_robot.Armlogik(newMove);
        // Kamera sollte InvalidOperationException machen wenn Hardware ned geht
        return _grid;
    }
}