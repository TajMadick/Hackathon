using Python.Runtime;

namespace Hackathon;

public class Camera
{
    public Camera()
    {
        Runtime.PythonDLL = @"C:\Users\Schule\Python311\python311.dll";

        PythonEngine.PythonHome = @"C:\Users\Schule\Python311";

        PythonEngine.Initialize();

        using (Py.GIL())
        {
            dynamic sys = Py.Import("sys");
            sys.path.append(@"C:\Users\Schule\Documents\HTL\Hackathon_2026\Code\Kamera");
        }

        PythonEngine.BeginAllowThreads();
    }

    public bool[,] GetGrid()
    {
        using (Py.GIL())
        {
            dynamic main = Py.Import("main");
            dynamic result = main.getBoard();

            bool[,] board = new bool[3, 3];

            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    board[row, col] = (bool)result[row][col];

            return board;
        }
    }
}
