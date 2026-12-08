using System;
using Unity.Mathematics;
using UnityEngine;

[CreateAssetMenu(menuName = "Player Movment")]
public class PlayerMovmentStats : ScriptableObject
{
    [Header("Walk")]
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

    [Header("Jump Visualization tool")]
    public bool show_Walk_Jump_Arc = false;
    public bool show_Run_Jump_Arc = false;
    public bool stop_On_collision = true;
    public bool Draw_Right = true;
    [Range(5,100)] public int arcResolution = 20;
    [Range(0, 500)] public int Visualization_Steps = 90;

    public float Gravity{get; private set;}
    public float Initial_Jump_Velocity {get; private set;}
    public float Adjusted_Jump_Height{get; private set;}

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
        Adjusted_Jump_Height = Jump_Height * JumpHeight_CompensationFactor;
        Gravity = -(2f * Adjusted_Jump_Height) / Mathf.Pow(Time_Till_JumpApex,2f);
        Initial_Jump_Velocity = Mathf.Abs(Gravity) * Time_Till_JumpApex;
    }
}
