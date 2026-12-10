using System.Globalization;
using System.Text;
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
        
        // Tests();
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


    private bool isAllowed()
    {
        return HardwareChecks().no_Error;
    }
    
    public void MakeMove(int row, int col)
    {
        PushBlock();
        
        OpenClaw();
        
        
        PressClock();

        // To not hit the clock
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
        Pose top = new Pose(Consts.POSE_ISOLATED_BLOCK.X, Consts.POSE_ISOLATED_BLOCK.Y, Consts.POSE_ISOLATED_BLOCK.Z, Consts.POSE_ISOLATED_BLOCK.RX, Consts.POSE_ISOLATED_BLOCK.RY, Consts.POSE_ISOLATED_BLOCK.RZ);
        top.Z += 0.01;
        Move(top);
        
        Move(Consts.POSE_ISOLATED_BLOCK);

        CloseClaw();

        MoveZ(0.1);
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
        if (!HardwareChecks().no_Error)
        {
            throw new InvalidOperationException("Stopped Robot! Hardware is not fully operational!");
        }
        
        _status.RobotMovement = RobotMovement.MOVING;
        
        _robotClient.MoveJ(pose, Consts.ROBOT_ACCEL, Consts.ROBOT_SPEED);
        
        _status.RobotMovement = RobotMovement.IDLE;
    }

    // Move to a specified Index on the Grid. Top Left is 0/0
    private void MoveToIndex(int row, int col)
    {
        Move(
            new Pose(Consts.POSE_FIRST_TILE.X - Consts.DISTANCE_TILES * col, Consts.POSE_FIRST_TILE.Y + Consts.DISTANCE_TILES * row, Consts.POSE_FIRST_TILE.Z, Consts.POSE_FIRST_TILE.RX, Consts.POSE_FIRST_TILE.RY,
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
        _status.RobotMovement = RobotMovement.RETRACTING_BOLT;
        
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, true);

        // Warten, bis der Zylinder wirklich wieder am hinteren Sensor (DI 4) angekommen ist
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!_robotClient.DigitalInputs[4] && sw.ElapsedMilliseconds < 1500)
        {
            Thread.Sleep(20);
        }        
        _status.RobotMovement = RobotMovement.IDLE;
    }

    // Extend the Bolt for Piece separation
    private void ExtendBolt()
    {
        _status.RobotMovement = RobotMovement.EXTENDING_BOLT;
        
        _robotClient.SetDigitalOutput(1, false);
        _robotClient.SetDigitalOutput(0, true);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!_robotClient.DigitalInputs[5] && sw.ElapsedMilliseconds < 1500)
        {
            Thread.Sleep(20);
        } 
        
        _status.RobotMovement = RobotMovement.IDLE;
    }

    private void PushBlock()
    {
        if (!isAllowed())
        {
            throw new InvalidOperationException("Hardware Error!");
        }
        
        if (_robotClient.DigitalInputs[6]) return;
        
        while (true)
        {
            if (!isAllowed()) throw new InvalidOperationException("Could not Extend the Bolt! Check the Sensors");
            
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
        
            if (inputs[4] == inputs[5] && (_status.RobotMovement != RobotMovement.EXTENDING_BOLT) && (_status.RobotMovement != RobotMovement.RETRACTING_BOLT))
            {
                _status.Bolt_Sensor_Error = true;
            }

            if (inputs[6] == inputs[7])
            {
                _status.Component_Sensor_Error = true;
            }

            _status.no_Error = !((_status.Component_Sensor_Error) | (_status.Bolt_Sensor_Error));

            return _status;
        }
    }

    public Status GetStatus()
    {
        if (_status.RobotMovement == RobotMovement.IDLE)
        {
            return HardwareChecks();
        }

        return _status;
    }

    public void VictoryDance(
        RobotClient robotClient,
        JointVector safeCenterSpot,
        double waveAmplitude = 0.25, // Radians (~14 deg) for shoulder/elbow wave
        int waveCycles = 3, // Number of up/down arm pumps during the spin
        double durationSeconds = 4.0, // Total duration of the 360 spin
        double dt = 0.02) // URScript servoj timestep (20 ms)
    {
        // 1. Move to your tucked, collision-free starting posture first
        robotClient.MoveJ(safeCenterSpot, a: 1, v: 1, blocking: true);

        // 2. Pick spin direction (+2*PI or -2*PI) so J0 stays inside [-6.28, +6.28] rad
        double fullTurn = safeCenterSpot.A <= 0 ? (2.0 * Math.PI) : (-2.0 * Math.PI);
        int steps = (int)(durationSeconds / dt);

        // 3. Build an atomic URScript function so there is zero network stutter
        var script = new StringBuilder();
        script.AppendLine("def victory_dance():");

        for (int i = 1; i <= steps; i++)
        {
            double progress = (double)i / steps;

            // Linear 360-degree base spin
            double j0 = safeCenterSpot.A + (fullTurn * progress);

            // Smooth sine wave (starts at 0 and ends at 0 so it returns cleanly to safeCenterSpot)
            double waveOffset = waveAmplitude * Math.Sin(waveCycles * 2.0 * Math.PI * progress);
            double j1 = safeCenterSpot.B - waveOffset; // Shoulder lifts up
            double j2 = safeCenterSpot.C + waveOffset; // Elbow bends counter-phase
            double j3 = safeCenterSpot.D - (waveOffset * 0.5);
            double j4 = safeCenterSpot.E;

            // Optional: twirl the gripper wrist (J5) 720 degrees during the spin
            double j5 = safeCenterSpot.F + (2.0 * Math.PI * progress);

            string line = string.Format(
                CultureInfo.InvariantCulture,
                "  servoj([{0:F5}, {1:F5}, {2:F5}, {3:F5}, {4:F5}, {5:F5}], 0, 0, {6:F3}, 0.1, 300)",
                j0, j1, j2, j3, j4, j5, dt);

            script.AppendLine(line);
        }

        // Smoothly settle back to the exact starting posture
        string endMove = string.Format(
            CultureInfo.InvariantCulture,
            "  movej([{0:F5}, {1:F5}, {2:F5}, {3:F5}, {4:F5}, {5:F5}], a=0.01, v=0.01)",
            safeCenterSpot.A, safeCenterSpot.B, safeCenterSpot.C,
            safeCenterSpot.D, safeCenterSpot.E, safeCenterSpot.F);

        script.AppendLine(endMove);
        script.AppendLine("end");

        // 4. Send the script (non-blocking at the library level) and wait for completion
        robotClient.SendCommand(script.ToString());
        Thread.Sleep(2 * ((int)(durationSeconds * 1000) + 600));

    robotClient.MoveJ(safeCenterSpot, a: 1, v: 1, blocking: true);
    }
    
    public void StackBlocks(bool[,] arr)
    {
        OpenClaw();

        int count = 0;
        
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                if (arr[i,j])
                {
                    StackBlock(i, j, count);

                    count++;
                }
            }
        }
    }


    private void StackBlock(int row, int col, int height)
    {
        GrabBlock(row, col);

        Pose target = Consts.POSE_STACK_SPOT;
        target.Z += height * Consts.BLOCK_HEIGHT;

        Pose curr = _robotClient.GetPose();
        curr.Y -= Consts.BLOCK_LENGTH;
        
        Move(target);
        
        OpenClaw();
        
        Move(curr);
    }

    private void GrabBlock(int row, int col)
    {
        MoveToIndex(row, col);
        MoveZ(-Consts.DISTANCE_BLOCK);
        
        CloseClaw();
        
        MoveZ(Consts.DISTANCE_BLOCK);
    }
    
    public void Tests()
    {
        //MakeMove(0, 0);
        
        Console.WriteLine("Test");
        
        //VictoryDance(_robotClient, Consts.SAFE);
        
        //Console.WriteLine(_robotClient.GetJointPositions());

        //Move(Consts.POSE_ISOLATED_BLOCK);
        
        bool[,] arr =
        {
            { true, false, false },
            { false, true, false },
            { false, false, true }
        };
        
        while (true)
        {
            //if (!HardwareChecks().no_Error) throw new InvalidOperationException();
            
            if (_robotClient.DigitalInputs[4])
            {
                ExtendBolt();
            }

            if (_robotClient.DigitalInputs[5])
            {
                RetractBolt();
            }
        }
        
        //StackBlocks(arr);
        

        //Move(Consts.POSE_ISOLATED_BLOCK);

        /*MoveZ(-Consts.DISTANCE_BLOCK);

        CloseClaw();

        MoveZ(Consts.DISTANCE_BLOCK);

        _robotClient.MoveJ(Consts.POSE_ISOLATED_BLOCK, 0.5, 0.5);

        MoveZ(0.1);
        */



        //Thread.Sleep(10);

        //CloseClaw();

        //MoveZ(0.1);

        //OpenClaw();

        //MakeMove(0,0);
        //PushBlock();

        //OpenClaw();
        /*while (true)
        {
            //if(_robotClient.DigitalInputs[4]) Console.WriteLine("Zylinder eingefahren!");
            //if (_robotClient.DigitalInputs[5]) Console.WriteLine("Zylinder ausgefahren!");

            if(_robotClient.DigitalInputs[6]) Console.WriteLine("Teil erkannt!");
            if (_robotClient.DigitalInputs[7]) Console.WriteLine("Teil nicht erkannt!");

        }*/

        //RetractBolt();


        // InvalidOperationException

        //Console.WriteLine(_robotClient.GetPose());

    }
}