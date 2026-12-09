using Fill.URLib;


namespace Hackathon;


/*
 * Block: 9x9 cm
 * Line: 2 mm
 *
 * Pos Mitte: 0.0055486898144025175,-0.3388952359616002,0.04685406467358877,-0.011341524537334063,3.0780306546658864,0.10011241960539094
 *
 * Abstand: 6 cm
 */

public class Robot
{
    private RobotClient _robotClient;
    
    public static Pose firstTile = new(0.09754869, -0.430895236, 0.04685406467358877, 0,
        Math.PI, 0);

    public static readonly double DISTANCE_BLOCK = 0.035;
    
    public static Pose freeForCam = new Pose(0.39485570596427383, -0.1542408181448363, 0.3970728090682924, -1.741629292959563,
        1.8885611470679007, -0.8891915482671535);

    public Robot()
    {
        _robotClient = new RobotClient("192.168.100.1");
        _robotClient.Connect(RobotClientType.PrimaryClient);
    }

    public void Deconstruct()
    {
        // Pressure Bolt
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, false);

        // Claw 
        _robotClient.SetDigitalOutput(2, false);
        _robotClient.SetDigitalOutput(3, false);
    }

    private void MoveZ(double dz)
    {
        var newPos = _robotClient.GetPose();
        newPos.Z += dz;
        _robotClient.MoveJ(newPos, 1, 1);
    }

    private void MoveToIndex(int x, int y)
    {
        _robotClient.MoveJ(
            new Pose(firstTile.X - 0.092 * x, firstTile.Y + 0.092 * y, firstTile.Z, firstTile.RX, firstTile.RY,
                firstTile.RZ), 1, 1);
    }

    private void CloseClaw()
    {
        _robotClient.SetDigitalOutput(2, false);
        _robotClient.SetDigitalOutput(3, true);
    }

    private void OpenClaw()
    {
        _robotClient.SetDigitalOutput(3, false);
        _robotClient.SetDigitalOutput(2, true);
    }

    private void RetractBolt()
    {
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, true);
    }

    private void ExtendBolt()
    {
        _robotClient.SetDigitalOutput(1, false);
        _robotClient.SetDigitalOutput(0, true);
    }
}