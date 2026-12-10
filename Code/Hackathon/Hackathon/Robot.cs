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
    private volatile RobotMovement _movement = RobotMovement.IDLE;

    private const int BoltStrokeTimeoutMs = 1500;
    private const int BoltPollIntervalMs = 20;
    private const int RetractedInput = 4;
    private const int ExtendedInput = 5;
    private volatile string? _boltFault;

    private const double PlacementJointSpeed = 0.25; // rad/s
    private const double PlacementJointAcceleration = 0.5; // rad/s²
    private const double PlacementLinearSpeed = 0.05; // m/s
    private const double PlacementLinearAcceleration = 0.2; // m/s²

    public Robot()
    {
        _robotClient = new RobotClient(Consts.ROBOT_IP);
        _robotClient.Connect(RobotClientType.PrimaryClient);

        HardwareChecks();
        
        //Tests();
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
        public string? BoltError { get; set; }
        public bool Component_Sensor_Error { get; set; }
        
        public RobotMovement RobotMovement { get; set; }
    }


    public void MakeMove(int row, int col)
    {
        if (!Consts.PlacementRoutes.TryGetValue((row, col), out var route) || route.Length < 2)
            throw new InvalidOperationException($"Placement route for row {row}, column {col} has not been taught.");

        PushBlock();
        
        OpenClaw();
        
        
        PressClock();

        // To not hit the clock
        Pose current = _robotClient.GetPose();
        Move(new Pose(current.X - 0.1, current.Y, current.Z, current.RX, current.RY, current.RZ));
        
        GetBlock();
        
        DropOffBlock(row, col, route);
        
        PressClock();
    }

    private void DropOffBlock(int row, int col, JointVector[] route)
    {
        RequireJointPosition(route[0]);
        for (int i = 1; i < route.Length; i++)
            MovePlacementJoint(route[i]);

        var hover = _robotClient.GetPose();
        var expected = FieldPose(row, col);
        const double positionTolerance = 0.003; // metres
        if (Math.Abs(hover.X - expected.X) > positionTolerance ||
            Math.Abs(hover.Y - expected.Y) > positionTolerance ||
            Math.Abs(hover.Z - expected.Z) > positionTolerance)
            throw new InvalidOperationException("The taught placement route ends outside the field approach.");

        var drop = new Pose(hover.X, hover.Y, expected.Z - Consts.DISTANCE_BLOCK,
            hover.RX, hover.RY, hover.RZ);
        MoveLinear(drop);
        OpenClaw();
        MoveLinear(hover);

        RequireJointPosition(route[^1]);
        for (int i = route.Length - 2; i >= 0; i--)
            MovePlacementJoint(route[i]);
    }

    private void RequireJointPosition(JointVector expected)
    {
        var actual = _robotClient.GetJointPositions();
        const double tolerance = 0.02; // radians, without wrapping to another revolution
        if (Math.Abs(actual.A - expected.A) > tolerance || Math.Abs(actual.B - expected.B) > tolerance ||
            Math.Abs(actual.C - expected.C) > tolerance || Math.Abs(actual.D - expected.D) > tolerance ||
            Math.Abs(actual.E - expected.E) > tolerance || Math.Abs(actual.F - expected.F) > tolerance)
            throw new InvalidOperationException("Robot joints differ from the taught placement route.");
    }

    private void MovePlacementJoint(JointVector target) => RunMotion(() =>
        _robotClient.MoveJ(target, PlacementJointAcceleration, PlacementJointSpeed, blocking: true));

    private void MoveLinear(Pose target) => RunMotion(() =>
        _robotClient.MoveL(target, PlacementLinearAcceleration, PlacementLinearSpeed, blocking: true));

    private void GetBlock()
    {
        Pose top = new Pose(Consts.POSE_ISOLATED_BLOCK.X, Consts.POSE_ISOLATED_BLOCK.Y, Consts.POSE_ISOLATED_BLOCK.Z, Consts.POSE_ISOLATED_BLOCK.RX, Consts.POSE_ISOLATED_BLOCK.RY, Consts.POSE_ISOLATED_BLOCK.RZ);
        top.Z += 0.01;
        Move(top);
        
        Move(Consts.POSE_ISOLATED_BLOCK);

        CloseClaw();

        var lifted = _robotClient.GetPose();
        lifted.Z += 0.1;
        MoveLinear(lifted);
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
        var newPos = _robotClient.GetPose();
        newPos.Z += dz;
        Move(newPos);
    }

    private void Move(Pose pose) => RunMotion(() =>
        _robotClient.MoveJ(pose, Consts.ROBOT_ACCEL, Consts.ROBOT_SPEED, blocking: true));

    private void RunMotion(Action command)
    {
        if (!HardwareChecks().no_Error)
        {
            throw new InvalidOperationException("Stopped Robot! Hardware is not fully operational!");
        }
        
        _movement = RobotMovement.MOVING;
        
        try
        {
            command();
        }
        finally
        {
            _movement = RobotMovement.IDLE;
        }
    }

    // Move to a specified Index on the Grid. Top Left is 0/0
    private static Pose FieldPose(int row, int col) =>
        new(Consts.POSE_FIRST_TILE.X - Consts.DISTANCE_TILES * col,
            Consts.POSE_FIRST_TILE.Y + Consts.DISTANCE_TILES * row, Consts.POSE_FIRST_TILE.Z,
            Consts.POSE_FIRST_TILE.RX, Consts.POSE_FIRST_TILE.RY, Consts.POSE_FIRST_TILE.RZ);

    private void MoveToIndex(int row, int col) => Move(FieldPose(row, col));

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

    private static string? BoltInputError(bool[] inputs, bool travelling)
    {
        if (inputs[RetractedInput] && inputs[ExtendedInput])
            return "Conflicting bolt sensors: DI4 (retracted) and DI5 (extended) are both active.";
        if (!travelling && !inputs[RetractedInput] && !inputs[ExtendedInput])
            return "Bolt position unknown: neither DI4 (retracted) nor DI5 (extended) is active.";
        return null;
    }

    private void MoveBolt(bool extend)
    {
        _movement = extend ? RobotMovement.EXTENDING_BOLT : RobotMovement.RETRACTING_BOLT;
        int targetInput = extend ? ExtendedInput : RetractedInput;
        int activeOutput = extend ? 0 : 1;

        _robotClient.SetDigitalOutput(1 - activeOutput, false);
        try
        {
            _robotClient.SetDigitalOutput(activeOutput, true);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < BoltStrokeTimeoutMs)
            {
                var inputs = _robotClient.DigitalInputs;
                if (BoltInputError(inputs, travelling: true) is { } fault)
                    throw new InvalidOperationException(fault);
                if (inputs[6] == inputs[7])
                    throw new InvalidOperationException("Component sensor signals DI6 and DI7 are inconsistent.");
                if (inputs[targetInput]) return;

                Thread.Sleep(BoltPollIntervalMs);
            }

            _boltFault = extend
                ? $"Extension timed out waiting for DI5 (extended) after {BoltStrokeTimeoutMs} ms."
                : $"Retraction timed out waiting for DI4 (retracted) after {BoltStrokeTimeoutMs} ms.";
            throw new InvalidOperationException(_boltFault);
        }
        catch
        {
            _robotClient.SetDigitalOutput(activeOutput, false);
            throw;
        }
    }

    private void PushBlock(bool skipIfPartReady = true)
    {
        var inputs = _robotClient.DigitalInputs;
        if (BoltInputError(inputs, travelling: false) is { } fault)
            throw new InvalidOperationException(_boltFault ?? fault);
        if (inputs[6] == inputs[7])
            throw new InvalidOperationException("Component sensor signals DI6 and DI7 are inconsistent.");

        bool startAtHome = inputs[RetractedInput];
        _boltFault = null;
        if (skipIfPartReady && inputs[6] && startAtHome) return;

        try
        {
            if (startAtHome) MoveBolt(extend: true);
            // Returning from extension confirms DI5 was observed, even if its pulse has ended.
            MoveBolt(extend: false);
        }
        finally
        {
            _movement = RobotMovement.IDLE;
        }
    }

    public Status HardwareChecks()
    {
        var movement = _movement;
        bool[] inputs = _robotClient.DigitalInputs;
        bool travelling = movement is RobotMovement.EXTENDING_BOLT or RobotMovement.RETRACTING_BOLT;
        string? boltError = _boltFault ?? BoltInputError(inputs, travelling);
        bool componentError = inputs[6] == inputs[7];
        return new Status
        {
            RobotMovement = movement,
            BoltError = boltError,
            Component_Sensor_Error = componentError,
            no_Error = boltError is null && !componentError
        };
    }

    public Status GetStatus() => HardwareChecks();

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
            PushBlock(skipIfPartReady: false);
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