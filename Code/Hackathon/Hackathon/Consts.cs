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
    public static readonly double ROBOT_ACCEL = 200;
    public static readonly double ROBOT_SPEED = 200;

    // Position of the first Tile, needed for calculating the rest with offsets
    public static readonly Pose POSE_FIRST_TILE = new(0.09754869, -0.430895236, 0.04685406467358877, 0, Math.PI, 0);
	
    public static readonly Pose POSE_CLOCK = new(0.3328084659973938,-0.04355713680715089,0.021396295924451497, 0, Math.PI, 0);
	
    public static readonly Pose POSE_ISOLATED_BLOCK = new(0.21338942567665253,0.04452427660138287,0.04533403302194103,-0.04361251174537955,2.9524246739287023,1.0139470781337379);
    public static readonly Pose POSE_ISOLATED_BLOCK2 = new(0.21189672041547422,0.060565777616430665,0.02358612644265176,0.07500370379302879,-2.942711399814134,-1.0774585584137921);
	

    // Distance to go down to a tile
    public static readonly double DISTANCE_BLOCK = 0.035;

    public static readonly double DISTANCE_TILES = 0.092;

    // Position of the Robot for the cam to look good
    public static readonly Pose POSE_FREE_CAM = new Pose(0.39485570596427383, -0.1542408181448363, 0.3970728090682924, -1.741629292959563, 1.8885611470679007, -0.8891915482671535);

}