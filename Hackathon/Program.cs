using Hackathon;

Algorithmus alg = new Algorithmus();
bool[,] inputArray =
{
    { true, false, false },
    { false, true, false },
    { false, false, false },
};
Algorithmus.Pos2D output = alg.GetBestPosition(inputArray);
Console.WriteLine(output.Row + " " + output.Col);