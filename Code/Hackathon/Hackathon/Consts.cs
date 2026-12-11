using Fill.URLib;

namespace Hackathon;

/*
 * Class for Consts
 *
 * Add more when needed
 */ 

public static class Consts
{
    public static readonly string ROBOT_IP = "192.168.100.1";
    public static readonly double ROBOT_ACCEL = 1;
    public static readonly double ROBOT_SPEED = 1;

    // Position of the first Tile, needed for calculating the rest with offsets
    public static readonly Pose POSE_FIRST_TILE = new(0.09754869, -0.430895236, 0.04685406467358877, 0, Math.PI, 0);
	
    public static readonly Pose POSE_CLOCK = new(0.3328084659973938,-0.04355713680715089,0.021396295924451497, 0, Math.PI, 0);

    public static readonly JointVector SAFE = new JointVector(-0.7631786505328577,-2.4420629940428675,2.033790890370504,-1.291958050136902,-0.15599090257753545,0.9579226970672607);

    public static readonly Pose POSE_STACK_SPOT = new(0, 0, 0, 0, Math.PI, 0);
    
    public static readonly Pose POSE_ISOLATED_BLOCK = new(0.20877534460787034,0.04812153934008929-0.103,0.02369904955676412,0,Math.PI,0.6108652);
    

    // Distance to go down to a tile
    public static readonly double DISTANCE_BLOCK = 0.03;

    public static readonly double DISTANCE_TILES = 0.092;

    public static readonly double BLOCK_HEIGHT = 0.025 + ROBOT_INACCURACY;

    public static readonly double BLOCK_LENGTH = 0.045 + ROBOT_INACCURACY;

    public static readonly double ROBOT_INACCURACY = 0.005;

    // Position of the Robot for the cam to look good
    public static readonly Pose POSE_FREE_CAM = new Pose(0.39485570596427383, -0.1542408181448363, 0.3970728090682924, -1.741629292959563, 1.8885611470679007, -0.8891915482671535);

}