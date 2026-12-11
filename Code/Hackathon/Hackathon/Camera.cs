using System.Runtime.InteropServices;
using Python.Runtime;

namespace Hackathon;

public class Camera
{
    public Camera()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            Runtime.PythonDLL = @"C:\Users\Schule\Python311\python311.dll";
            PythonEngine.PythonHome = @"C:\Users\Schule\Python311";
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            // HIER oben (vor Initialize) muss Python 3.13 bzw. 3.11 stehen:
            Runtime.PythonDLL = "/usr/lib64/libpython3.13.so.1.0"; 
        }

        PythonEngine.Initialize();

        using (Py.GIL())
        {
            dynamic sys = Py.Import("sys");

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                sys.path.append(@"C:\Users\Schule\Documents\HTL\Hackathon_2026\Code\Kamera");
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                // HIER unten gehört wieder der Pfad zu deinem Kamera-Ordner hin:
                sys.path.append("/home/alex/Code/CSharp/Hackathon/Code/Kamera");
            }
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
