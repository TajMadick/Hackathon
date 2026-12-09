using Fill.URLib;


namespace Hackathon;


/*
 * Class of the Robots Controlls
 * 
 * Block: 9x9 cm
 * Line: 2 mm
 *
 * Abstand: 6 cm
 * 
 * TODOs:
 * Error Handling -> Exeptions!
 * Clean Functions to call + :)
*/

public class Robot
{
    private RobotClient _robotClient;

    public Robot()
    {
        _robotClient = new RobotClient(Consts.ROBOT_IP);
        _robotClient.Connect(RobotClientType.PrimaryClient);
    }

    ~Robot()
    {
        // Cleanup for Robot

        // Pressure Bolt
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, false);

        // Claw 
        _robotClient.SetDigitalOutput(2, false);
        _robotClient.SetDigitalOutput(3, false);
    }

    // Move the Arm up/down for dz
    private void MoveZ(double dz)
    {
        var newPos = _robotClient.GetPose();
        newPos.Z += dz;
        _robotClient.MoveJ(newPos, Consts.ROBOT_ACCEL, Consts.ROBOT_SPEED);
    }

    // Move to a specified Index on the Grid. Top Left is 0/0
    private void MoveToIndex(int x, int y)
    {
        _robotClient.MoveJ(
            new Pose(Consts.POSE_FIRST_TILE.X - Consts.DISTANCE_TILES * x, Consts.POSE_FIRST_TILE.Y + Consts.DISTANCE_TILES * y, Consts.POSE_FIRST_TILE.Z, Consts.POSE_FIRST_TILE.RX, Consts.POSE_FIRST_TILE.RY,
				Consts.POSE_FIRST_TILE.RZ), Consts.ROBOT_ACCEL, Consts.ROBOT_SPEED);
    }

    // Close the Claw of the Robot
    private void CloseClaw()
    {
        _robotClient.SetDigitalOutput(2, false);
        _robotClient.SetDigitalOutput(3, true);
    }

    // Open the Claw of the Robot
    private void OpenClaw()
    {
        _robotClient.SetDigitalOutput(3, false);
        _robotClient.SetDigitalOutput(2, true);
    }

    // Pull back the Bolt for Piece seperation
    private void RetractBolt()
    {
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, true);
    }

    // Extend the Bolt for Piece seperation
    private void ExtendBolt()
    {
        _robotClient.SetDigitalOutput(1, false);
        _robotClient.SetDigitalOutput(0, true);
    }
}