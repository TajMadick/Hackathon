using System.Globalization;
using System.Runtime.InteropServices.JavaScript;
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
    public RobotMovement _movement { get; set; }
    private InternalStatus _internal = new InternalStatus();
    public bool HardwareOverride = false;
    
    private readonly Lock _status_lock = new Lock();

    public Robot()
    {
        _robotClient = new RobotClient(Consts.ROBOT_IP);
        _robotClient.Connect(RobotClientType.PrimaryClient);

        _movement = RobotMovement.IDLE;
        InternalHardwareCheck();
        
        Tests();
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

    private void Cleanup()
    {
        // Pressure Bolt
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, false);

        // Claw 
        //_robotClient.SetDigitalOutput(2, false);
        //_robotClient.SetDigitalOutput(3, false);
    }

    public enum RobotMovement
    {
        FAULTED,
        
        IDLE,
        MOVING,
        
        OPENENG_CLAW,
        CLOSING_CLAW,
        
        PRESS_CLOCK,
        
        EXTENDING_BOLT,
        RETRACTING_BOLT
    }
    
    private enum InternalError
    {
        BACK_BOLT_SENSOR,
        FRONT_BOLT_SENSOR,
        CAMERA_ERROR,
        COMPONENT_SENSOR
    }
    
    private struct InternalStatus
    {
        public bool hasError
        {
            get
            {
                return errors.Count > 0;
            }
        }
        
        public List<InternalError> errors;

        public InternalStatus()
        {
            errors = new List<InternalError>();
        }
    }
    
    // 3. Neue Methode für Game.cs:
    public void SetCameraError(bool hasError)
    {
        lock (_status_lock)
        {
            if (hasError)
            {
                if (!_internal.errors.Contains(InternalError.CAMERA_ERROR))
                    _internal.errors.Add(InternalError.CAMERA_ERROR);
            }
            else
            {
                _internal.errors.Remove(InternalError.CAMERA_ERROR);
            }
        }
    }
    
    public struct UIStatus
    {
        public bool no_Error { get; set; }
        public bool Bolt_Sensor_Error { get; set; }
        public bool Component_Sensor_Error { get; set; }
        public RobotMovement robotMovement { get; set; }
    }
    
    public UIStatus GetUIStatus()
    {
        UIStatus _status = new UIStatus();
        
        lock (_status_lock)
        {
            bool[] inputs = _robotClient.DigitalInputs;
            
            _status.Bolt_Sensor_Error = false;
            _status.Component_Sensor_Error = false;

            _status.robotMovement = _movement;

            if (_internal.hasError)
            {
                foreach (InternalError err in _internal.errors)
                {
                    switch (err)
                    {
                        case InternalError.BACK_BOLT_SENSOR:
                        case InternalError.FRONT_BOLT_SENSOR:
                            _status.Bolt_Sensor_Error = true;
                            break;
                        
                        case InternalError.COMPONENT_SENSOR:
                            _status.Component_Sensor_Error = true;
                            break;
                    }
                }
                
            }

            _status.no_Error = !((_status.Component_Sensor_Error) | (_status.Bolt_Sensor_Error));

            return _status;
        }
    }
    
    public void MakeMove(int row, int col)
    {
        if (HardwareOverride) _internal.errors.Clear();
        
        try
        {
            InternalHardwareCheck();
            
            PushBlock();
        
            OpenClaw();
            
            PressClock();

            // To not hit the clock
            //Pose path = TransformPose(_robotClient.GetPose(), -0.1, 0, 0);
            //Move(path);
        
            GetBlock();
        
            DropOffBlock(row, col);
        
            PressClock();
        }
        catch (HardwareFaultException hardwareException)
        {
            Console.WriteLine(hardwareException);
            _movement = RobotMovement.FAULTED;
            
            Cleanup();
        }
        
    }
    
    // Extend the Bolt for Piece separation
    private void ExtendBolt()
    {
        _movement = RobotMovement.EXTENDING_BOLT;
        
        _robotClient.SetDigitalOutput(1, false);
        _robotClient.SetDigitalOutput(0, true);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        
        while (!_robotClient.DigitalInputs[5] && sw.ElapsedMilliseconds < 2000)
        {
            Thread.Sleep(20);
        }

        if (sw.ElapsedMilliseconds > 2000)
        {
            if (!HardwareOverride)
            {
                if (!_internal.errors.Contains(InternalError.FRONT_BOLT_SENSOR)) _internal.errors.Add(InternalError.FRONT_BOLT_SENSOR);
                throw new HardwareFaultException(
                    "Stopped Robot! Hardware is not fully Operational! Front Bolt Sensor Error!");
            }
            
            RetractBolt();
            
            _robotClient.SetDigitalOutput(0, false);
            
        }
        else
        {
            _internal.errors.Remove(InternalError.FRONT_BOLT_SENSOR);
        }
        
        _movement = RobotMovement.IDLE;
    }
    
    // Pull back the Bolt for Piece separation
    private void RetractBolt()
    {
        _movement = RobotMovement.RETRACTING_BOLT;
        
        _robotClient.SetDigitalOutput(0, false);
        _robotClient.SetDigitalOutput(1, true);

        // Warten, bis der Zylinder wirklich wieder am hinteren Sensor (DI 4) angekommen ist
        var sw = System.Diagnostics.Stopwatch.StartNew();
        
        while (!_robotClient.DigitalInputs[4] && sw.ElapsedMilliseconds < 1500)
        {
            Thread.Sleep(20);
        }
        
        if (sw.ElapsedMilliseconds < 1500)
        {
            _robotClient.SetDigitalOutput(1, false);

            if (!HardwareOverride)
            {
                _internal.errors.Add(InternalError.BACK_BOLT_SENSOR);
                throw new HardwareFaultException(
                    "Stopped Robot! Hardware is not fully Operational! Back Bolt Sensor Error!");
            }
            
        }
        else
        {
            _internal.errors.Remove(InternalError.BACK_BOLT_SENSOR);
        }
        
        _movement = RobotMovement.IDLE;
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
        Pose top = TransformPose(Consts.POSE_ISOLATED_BLOCK, 0, 0, 0.05);
        Move(top);
        
        Move(Consts.POSE_ISOLATED_BLOCK);

        CloseClaw();

        MoveZ(0.1);
    }
    
    private void PressClock()
    {
        Move(Consts.POSE_CLOCK);

        _movement = RobotMovement.PRESS_CLOCK;
        
        MoveZ(-0.01);
        MoveZ(0.01);
    }
    
    // Move the Arm up/down for dz
    private void MoveZ(double dz)
    {
        Pose transformed = TransformPose(_robotClient.GetPose(), 0, 0, dz);
        Move(transformed);
    }

    private void Move(Pose pose)
    {
        InternalHardwareCheck();
        
        _movement = RobotMovement.MOVING;
        
        _robotClient.MoveJ(pose, Consts.ROBOT_ACCEL, Consts.ROBOT_SPEED);
        
        _movement = RobotMovement.IDLE;
    }

    // Move to a specified Index on the Grid. Top Left is 0/0
    private void MoveToIndex(int row, int col)
    {
        Pose pose = TransformPose(Consts.POSE_FIRST_TILE, -Consts.DISTANCE_TILES * col, Consts.DISTANCE_TILES * row, 0);
        
        Move(pose);
    }

    // Close the Claw of the Robot
    private void CloseClaw()
    {
        _movement = RobotMovement.CLOSING_CLAW;
        
        _robotClient.SetDigitalOutput(2, false);
        _robotClient.SetDigitalOutput(3, true);
        
        _movement = RobotMovement.IDLE;
    }

    // Open the Claw of the Robot
    private void OpenClaw()
    {
        _movement = RobotMovement.OPENENG_CLAW;
        
        _robotClient.SetDigitalOutput(3, false);
        _robotClient.SetDigitalOutput(2, true);

        _movement = RobotMovement.IDLE;
    }

    // Seperates 1 Block of the Stack
    private void PushBlock()
    {
        InternalHardwareCheck();
        
        if (_robotClient.DigitalInputs[6]) return;
        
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

    private void InternalHardwareCheck()
    {
        if (_internal.errors.Contains(InternalError.CAMERA_ERROR))
        {
            throw new HardwareFaultException(
                "Stopped Robot! Hardware is not fully Operational! Camera Error!");
        } 
        
        if (HardwareOverride) return;
        
        bool[] inputs = _robotClient.DigitalInputs;

        if (inputs[4] == inputs[5])
        {
            _internal.errors.Add(InternalError.BACK_BOLT_SENSOR);
            throw new HardwareFaultException(
                "Stopped Robot! Hardware is not fully Operational! Back Bolt Sensor Error!");
        }
        else
        {
            _internal.errors.Remove(InternalError.BACK_BOLT_SENSOR);
        }

        if (inputs[6] == inputs[7])
        {
            _internal.errors.Add(InternalError.COMPONENT_SENSOR);
            throw new HardwareFaultException(
                "Stopped Robot! Hardware is not fully Operational! Component Sensor Error!");
        }
        else
        {
            _internal.errors.Remove(InternalError.COMPONENT_SENSOR);
        }
    }
    
    

    private void GrabBlock(int row, int col)
    {
        MoveToIndex(row, col);
        MoveZ(-Consts.DISTANCE_BLOCK);
        
        CloseClaw();
        
        MoveZ(Consts.DISTANCE_BLOCK);
    }

    private Pose TransformPose(Pose pose, double dx, double dy, double dz, double drx = 0, double dry = 0, double drz = 0)
    {
        return new Pose(pose.X + dx, pose.Y + dy, pose.Z + dz, pose.RX + drx, pose.RY + dry,pose.RZ + drz);
    }
    
    public void Tests()
    {
        RetractBolt();
        MakeMove(0, 0);
        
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
        
        /*while (true)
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
        }*/
        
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
    
    
    
    // Custom Exception for Hardware fails    
    [Serializable]
    private class HardwareFaultException : Exception
    {
        public List<InternalError> Errors = new List<InternalError>();
        
        public HardwareFaultException ()
        {}

        public HardwareFaultException (string message) 
            : base(message)
        {}

        public HardwareFaultException(string message, List<InternalError> errors)
            : base(message)
        {
            foreach (InternalError err in errors)
            {
                Errors.Add(err);
            }
        }
        
        public HardwareFaultException(string message, InternalError err)
            : base(message)
        {
            Errors.Add(err);
        }

        public HardwareFaultException (string message, Exception innerException)
            : base (message, innerException)
        {}    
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
        
        Pose target = TransformPose(Consts.POSE_STACK_SPOT, 0, 0, height * Consts.BLOCK_HEIGHT);
        Pose back = TransformPose(_robotClient.GetPose(), 0, -Consts.BLOCK_LENGTH, 0);
        
        Move(target);
        OpenClaw();
        Move(back);
    }
}