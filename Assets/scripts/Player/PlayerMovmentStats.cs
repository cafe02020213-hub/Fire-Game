using System;
using Unity.Mathematics;
using UnityEngine;

[CreateAssetMenu(menuName = "Player Movment")]
public class PlayerMovmentStats : ScriptableObject
{
    [Header("Walk")]
    [Range(0f,1f)] public float Movethreshold = 0.25f;
    [Range(1f, 100f)] public float max_Walk_Speed = 12.5f;
    [Range(0.25f, 50f)] public float Ground_Aceleration = 5f;
    [Range(0.25f, 50f)] public float Ground_Deceleration = 20f;
    [Range(0.25f, 50f)] public float Air_Aceleration = 5f;
    [Range(0.25f, 50f)] public float Air_Deceleration = 5f;

    [Header("Run")]
    [Range(1f, 100f)] public float max_Run_Speed = 20f;

    [Header("Grounded/Collision Checks")]
    public LayerMask GroundLayer;
    public float GroundDetection_Ray_lenght = 0.02f;
    public float HeadDetection_Ray_Lenght = 0.02f;
    [Range(0f, 1f)] public float Head_With = 0.75f;

    [Header("Jump")]
    public float Jump_Height =6.5f;
    [Range(1f, 1.1f)] public float JumpHeight_CompensationFactor = 1.054f;
    public float Time_Till_JumpApex = 0.35f;
    [Range(0.01f,5f)] public float Gavity_onRelease_Multiplayer = 2f;
    public float Max_Fall_Speed = 26;
    [Range(1,5)] public int number_of_Jumps_allowed = 2;

    [Header("Jump Cut")]
    [Range(0.02f, 0.03f)] public float Time_For_Upwards_Cancel = 0.027f;

    [Header("Jump Apex")]
    [Range(0.5f,1f)] public float ApexThreshold = 0.97f;
    [Range(0.01f,1f)] public float ApexHangTime = 0.075f;

    [Header("Jump Buffer")]
    [Range(0f,1f)] public float JumpBufferTime = 0.125f;

    [Header("Jump coyote Time")]
    [Range(0f,1f)] public float Jump_Coyote_Time = 0.1f;

    [Header("Debug")]
    public bool Debug_Show_isGrounded_Box;
    public bool Debug_Show_HeadBump_Box;
    public bool Debug_show_Wall_hitbox;

    [Header("Jump Visualization tool")]
    public bool show_Walk_Jump_Arc = false;
    public bool show_Run_Jump_Arc = false;
    public bool stop_On_collision = true;
    public bool Draw_Right = true;
    [Range(5,100)] public int arcResolution = 20;
    [Range(0, 500)] public int Visualization_Steps = 90;

    [Header("Dash Vizualisation Tool")]
    public readonly Vector2[] DashDirections = new Vector2[]
    {
        new Vector2(0,0), //Nothing
        new Vector2(1,0), //Right
        new Vector2(1,1).normalized, //Top-Right
        new Vector2(0,1), //Up
        new Vector2(-1,1).normalized, //Top-Left
        new Vector2(-1,0), //left
        new Vector2(-1,-1).normalized, //Bottom-Left
        new Vector2(0,-1), //Down
        new Vector2(1,-1).normalized, //Bottom-Right
    };

    [Header("Wall Jump")]
    public bool Can_Wall_Jump = true;
    public bool reset_Jumps_On_Wall_slide = true;
    [Range(0.25f, 50f)] public float Wall_Jump_Aceleration = 5f;
    [Range(0.25f,50f)] public float Wall_Jump_Deceleration = 5f;
    public Vector2 Wall_Jump_Direction = new Vector2(-20f, 6.5f);
    [Range(0f, 1f)] public float Wall_Jump_Post_Buffer_Time =  0.125f;
    [Range(0.01f, 5f)] public float Wall_Jump_Gravity_On_Release_Multiplier = 1f;


    [Header("wall jump collisions")]
    public float Wall_Detection_Ray_Lenght = 0.125f;
    public float Wall_Detection_Ray_Heigh_Multiplaier = 0.9f;
    
    [Header("Wall Slide")]
    public bool can_Wall_Slide;
    [Min(0.01f)] public float Wall_Slide_Speed = 5f;
    [Range(0.25f, 50f)] public float Wall_Slide_deceleration_speed = 50;

    [Header("Dash")]
    public bool can_Dash;
    [Range(0f, 1f)] public float Dash_Time = 0.11f;
    [Range(1f, 200f)] public float DashSpeed = 40f;
    [Range(0f, 1f)] public float Time_Btw_Dashes_OnGround = 0.225f;
    public bool Reset_Dash_On_Wall_Slide = true;
    [Range(0, 5)] public int Number_Of_Dashes = 2;
    [Range(0f,0.5f)] public float Dash_Diagonal_bias = 0.4f;

    [Header("Dash Cancel Time")]
    [Range(0.01f, 5f)] public float  Dash_Gravity_On_Release_Multiplier = 1f;
    [Range(0.02f, 0.3f)] public float Dash_Time_For_Upwards_Cancel = 0.027f;

    //Jump
    public float Gravity{get; private set;}
    public float Initial_Jump_Velocity {get; private set;}
    public float Adjusted_Jump_Height{get; private set;}


     //Wall jump
    public float Wall_Jump_Gravity{get; private set;}
    public float Initial_Wall_Jump_Velocity {get; private set;}
    public float Adjusted_Wall_Jump_Height{get; private set;}

    private void OnValidate()
    {
         Calculate_Values();
    }
    private void OnEnable()
    {
        Calculate_Values();
    }

    private void Calculate_Values()
    {
        //JUmp
        Adjusted_Jump_Height = Jump_Height * JumpHeight_CompensationFactor;
        Gravity = -(2f * Adjusted_Jump_Height) / Mathf.Pow(Time_Till_JumpApex,2f);
        Initial_Jump_Velocity = Mathf.Abs(Gravity) * Time_Till_JumpApex;

        //Wall-JUmp
        Adjusted_Wall_Jump_Height = Wall_Jump_Direction.y * JumpHeight_CompensationFactor;
        Wall_Jump_Gravity = -(2f * Adjusted_Wall_Jump_Height) / Mathf.Pow(Time_Till_JumpApex,2f);
        Initial_Wall_Jump_Velocity = Mathf.Abs(Wall_Jump_Gravity) * Time_Till_JumpApex;
    }
}
