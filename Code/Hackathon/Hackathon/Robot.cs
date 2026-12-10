using Fill.URLib;


namespace Hackathon;


/*
 * Class of the Robots Controls
 * 
 * Block: 9x9 cm
 * Line: 2 mm
 *
 * Abstand: 6 cm
 * 
 * TODOs:
 * Error Handling -> Exceptions!
 * Clean Functions to call + :)
*/

public class Robot
{
    private readonly RobotClient _robotClient;
    private Status _status;
    private readonly Lock _status_lock = new Lock();

    public Robot()
    {
        _robotClient = new RobotClient(Consts.ROBOT_IP);
        _robotClient.Connect(RobotClientType.PrimaryClient);

        _status.RobotMovement = RobotMovement.IDLE;
        HardwareChecks();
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

    public enum RobotMovement
    {
        IDLE,
        MOVING,
        
        OPENENG_CLAW,
        CLOSING_CLAW,
        
        PRESS_CLOCK,
        
        EXTENDING_BOLT,
        RETRACTING_BOLT
    }

    public struct Status
    {
        public bool no_Error { get; set; }
        public bool Bolt_Sensor_Error { get; set; }
        public bool Component_Sensor_Error { get; set; }
        
        public RobotMovement RobotMovement { get; set; }
    }


    public void MakeMove(int row, int col)
    {
        OpenClaw();
        
        //PushBlock();
        
        
        PressClock();

        Pose current = _robotClient.GetPose();
        Move(new Pose(current.X - 0.1, current.Y, current.Z, current.RX, current.RY, current.RZ));
        
        GetBlock();
        
        
        DropOffBlock(row, col);
        
        
        PressClock();
    }

    private void DropOffBlock(int x, int y)
    {
        MoveToIndex(x, y);
        
        MoveZ(-Consts.DISTANCE_BLOCK);
        
        OpenClaw();
        
        MoveZ(Consts.DISTANCE_BLOCK);
    }
    
    private void GetBlock()
    {
        Move(Consts.POSE_ISOLATED_BLOCK);
        
        Move(Consts.POSE_ISOLATED_BLOCK2);
        
        CloseClaw();
        
        Move(Consts.POSE_ISOLATED_BLOCK);
    }
    
    private void PressClock()
    {
        Move(Consts.POSE_CLOCK);

        _status.RobotMovement = RobotMovement.PRESS_CLOCK;
        
        MoveZ(-0.01);
        MoveZ(0.01);
    }
    
    // Move the Arm up/down for dz
    private void MoveZ(double dz)
    {
        var newPos = _robotClient.GetPose();
        newPos.Z += dz;
        Move(newPos);
    }

    private void Move(Pose pose)
    {
        _status.RobotMovement = RobotMovement.MOVING;
        
        _robotClient.MoveJ(pose, Consts.ROBOT_ACCEL, Consts.ROBOT_SPEED);
    }

    // Move to a specified Index on the Grid. Top Left is 0/0
    private void MoveToIndex(int x, int y)
    {
        Move(
            new Pose(Consts.POSE_FIRST_TILE.X - Consts.DISTANCE_TILES * x, Consts.POSE_FIRST_TILE.Y + Consts.DISTANCE_TILES * y, Consts.POSE_FIRST_TILE.Z, Consts.POSE_FIRST_TILE.RX, Consts.POSE_FIRST_TILE.RY,
				Consts.POSE_FIRST_TILE.RZ));
    }

    // Close the Claw of the Robot
    private void CloseClaw()
    {
        _status.RobotMovement = RobotMovement.CLOSING_CLAW;
        
        _robotClient.SetDigitalOutput(2, false);
        _robotClient.SetDigitalOutput(3, true);
        
        _status.RobotMovement = RobotMovement.IDLE;
    }

    // Open the Claw of the Robot
    private void OpenClaw()
    {
        _status.RobotMovement = RobotMovement.OPENENG_CLAW;
        
        _robotClient.SetDigitalOutput(3, false);
        _robotClient.SetDigitalOutput(2, true);

        _status.RobotMovement = RobotMovement.IDLE;
    }

    // Pull back the Bolt for Piece separation
    private void RetractBolt()
    {
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, true);
    }

    // Extend the Bolt for Piece separation
    private void ExtendBolt()
    {
        _robotClient.SetDigitalOutput(1, false);
        _robotClient.SetDigitalOutput(0, true);
    }

    private void PushBlock()
    {
        while (true)
        {
            if (_robotClient.DigitalInputs[4])
            {
                ExtendBolt();
            }

            if (_robotClient.DigitalInputs[5])
            {
                RetractBolt();
                return;
            }
        }
    }
    
    public Status HardwareChecks()
    {
        lock (_status_lock)
        {
            bool[] inputs = _robotClient.DigitalInputs;
            
            _status.no_Error = false;
            _status.Bolt_Sensor_Error = false;
            _status.Component_Sensor_Error = false;
        
            if (inputs[4] == inputs[5])
            {
                _status.Bolt_Sensor_Error = true;
            } 

            if (inputs[6] == inputs[7] && (_status.RobotMovement != RobotMovement.EXTENDING_BOLT && _status.RobotMovement != RobotMovement.RETRACTING_BOLT))
            {
                _status.Component_Sensor_Error = true;
            }

            _status.no_Error = !((_status.Component_Sensor_Error) | (_status.Bolt_Sensor_Error));

            return _status;
        }
    }

    public Status GetStatus()
    {
        return HardwareChecks();
    }
    
    public void Tests()
    {
        //Move(Consts.POSE_CLOCK);
        
        //OpenClaw();
        
        //MakeMove(0,0);
        //PushBlock();
        
        //OpenClaw();
        /*while (true)
        {
            if(_robotClient.DigitalInputs[4]) Console.WriteLine("Zylinder eingefahren!");
            if (_robotClient.DigitalInputs[5]) Console.WriteLine("Zylinder ausgefahren!");
        }
        
        RetractBolt();*/
        
        
        // InvalidOperationException
        
        //Console.WriteLine(_robotClient.GetPose());
        
    }
}