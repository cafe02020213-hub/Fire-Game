using NUnit.Framework;
using Unity.Mathematics;
using Unity.Mathematics.Geometry;
using UnityEditor.ShaderGraph;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovment : MonoBehaviour
{
    [Header("References")]
    public PlayerMovmentStats move_Stats;
    [SerializeField] private Collider2D feet_Col;
    [SerializeField] private Collider2D body_Col;

    private Rigidbody2D rb;

    //Variables de movimiento
    private Vector2 move_Velocity;
    private bool is_Facing_Right;

    //variables de deteccion de collisiones
    private RaycastHit2D ground_Hit;
    private RaycastHit2D head_hit;
    private bool isGrounded;
    private bool bumped_head;

    //variables jump
    public float VerticalVelocity {get;private set;}
    private bool isJumping;
    private bool is_Fast_Falling;
    private bool is_Falling;
    private float fast_Fall_time;
    private float fast_Fall_Release_Speed;
    private int number_of_jumps_used;

    //variables Apex
    private float apex_Point;
    private float Time_Past_Apex_Threshold;
    private bool isPast_Apex_Threshold;

    //variables jump buffer
    private float jump_Buffer_Timer;
    private bool jump_Released_During_Buffer;

    //coyote time vars
    private float coyote_Timer;

    private void Awake()
    {
        is_Facing_Right = true;
        rb = GetComponent<Rigidbody2D>();
    }
    private void Update()
    {
        CountTimers();
        JumpChecks();
    }

    private void OnDrawGizmos()
    {
        if (move_Stats.show_Walk_Jump_Arc)
        {
            DrawJumpArc(move_Stats.max_Walk_Speed, Color.white);
        }

        if (move_Stats.show_Run_Jump_Arc)
        {
            DrawJumpArc(move_Stats.max_Run_Speed, Color.red);
        }
    }

    private void FixedUpdate()
    {
        CollisionChecks();
        Jump();
        if (isGrounded)
        {
            Move(move_Stats.Ground_Aceleration,move_Stats.Ground_Deceleration,InputManager.Movement);
        }
        else
        {
            Move(move_Stats.Air_Aceleration,move_Stats.Air_Deceleration,InputManager.Movement);
        }
    }
    #region Movment

    private void Move( float aceleration, float deceleration, Vector2 moveInput)
    {
        TurnCheck(moveInput);

        if(moveInput != Vector2.zero) //checamos si se quiere mover
        {
            Vector2 targetVelocity = Vector2.zero;
            if (InputManager.isRuning)
            {
                targetVelocity = new Vector2(moveInput.x, 0f) * move_Stats.max_Run_Speed;
            }
            else{
                targetVelocity = new Vector2(moveInput.x,0f) * move_Stats.max_Walk_Speed;
            }

            move_Velocity = Vector2.Lerp(move_Velocity, targetVelocity, aceleration * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(move_Velocity.x,rb.linearVelocityY);
        }
      
        else if(moveInput == Vector2.zero)
        {
            move_Velocity = Vector2.Lerp(move_Velocity,Vector2.zero,deceleration * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(move_Velocity.x, rb.linearVelocityY);
        }
    }
    
    private void TurnCheck(Vector2 moveInput)
    {
        if(is_Facing_Right && moveInput.x < 0)
        {
            Turn(false);
        }

        else if(!is_Facing_Right && moveInput.x > 0)
        {
            Turn(true);
        }
    }

    private void Turn(bool turnRight)
    {
        if (turnRight)
        {
            is_Facing_Right = true;
            transform.Rotate(0f,180f,0f);
        }
        else
        {
            is_Facing_Right = false;
            transform.Rotate(0f,-180f,0f);
        }
    }
   
    #endregion

    #region  Jump
    
    private void JumpChecks()
    {
        //jumped pressed
        if(InputManager.JumpWasPressed)
        {
         jump_Buffer_Timer = move_Stats.JumpBufferTime;
         jump_Released_During_Buffer = false;
        }

        //jump release
        if (InputManager.JumpWasReleased)
        {
            if(jump_Buffer_Timer > 0f)
            {
                jump_Released_During_Buffer = true;
            }

            if(isJumping && VerticalVelocity > 0f)
            {
                if (isPast_Apex_Threshold)
                {
                    isPast_Apex_Threshold = false;
                    is_Fast_Falling = true;
                    fast_Fall_time = move_Stats.Time_For_Upwards_Cancel;
                    VerticalVelocity = 0f;
                }
                else
                {
                    is_Fast_Falling = true;
                    fast_Fall_Release_Speed = VerticalVelocity;
                }
            }
        }
        
        //initiate jump with jump buffering and coyote Time  
        if(jump_Buffer_Timer > 0f && !isJumping &&(isGrounded || coyote_Timer > 0f))
        {
            InitiateJump(1);

            if (jump_Released_During_Buffer)
            {
                is_Fast_Falling = true;
                fast_Fall_Release_Speed = VerticalVelocity;
            }
        }

        //double jump
        else if(jump_Buffer_Timer > 0f && isJumping && number_of_jumps_used < move_Stats.number_of_Jumps_allowed)
        {
            is_Fast_Falling = false;
            InitiateJump(1);
        }

        // air jump after coyote
        else if (jump_Buffer_Timer > 0f && is_Falling && number_of_jumps_used < move_Stats.number_of_Jumps_allowed -1)
        {
            InitiateJump(2);
            is_Fast_Falling = false;
        }
    
       if((isJumping || is_Falling) && isGrounded && VerticalVelocity <= 0f)
        {
            isJumping = false;
            is_Falling = false;
            is_Fast_Falling = false;
            fast_Fall_time = 0f;
            isPast_Apex_Threshold = false;
            number_of_jumps_used = 0;

            VerticalVelocity = Physics2D.gravity.y;
        }
    }

    private void InitiateJump(int _number_of_jumps_used)
    {
        if (!isJumping)
        {
            isJumping = true;
        }

        jump_Buffer_Timer = 0f;
        number_of_jumps_used += _number_of_jumps_used;
        VerticalVelocity = move_Stats.Initial_Jump_Velocity;
    }
    private void Jump()
    {
        //aplicando gravedad
        if( isJumping){
            
            //revisando si choca en la cabeza
            if (bumped_head)
            {
                is_Fast_Falling = true;
            }

        //gravedad al acender
            if(VerticalVelocity >= 0f)
            {
                apex_Point = Mathf.InverseLerp(move_Stats.Initial_Jump_Velocity,0f,VerticalVelocity);

                if(apex_Point > move_Stats.ApexThreshold)
                {
                    if (!isPast_Apex_Threshold)
                    {
                        isPast_Apex_Threshold= true;
                        Time_Past_Apex_Threshold = 0f;
                    }

                    if (isPast_Apex_Threshold)
                    {
                        Time_Past_Apex_Threshold += Time.fixedDeltaTime;
                        if(Time_Past_Apex_Threshold < move_Stats.ApexHangTime)
                        {
                            VerticalVelocity = 0f;
                        }
                        else
                        {
                            VerticalVelocity = -0.01f;
                        }
                    }
                }
                //gravedad al acender sin apex treshold
                else
                {
                    VerticalVelocity += move_Stats.Gravity *Time.fixedDeltaTime;
                    if (isPast_Apex_Threshold)
                    {
                        isPast_Apex_Threshold = false;
                    }    
                }
            }

            //gravity on decending
            else if (!is_Fast_Falling)
            {
                VerticalVelocity += move_Stats.Gravity * move_Stats.Gavity_onRelease_Multiplayer * Time.fixedDeltaTime;
            }
            else if (VerticalVelocity < 0f)
        {
            if (!is_Falling)
            {
                is_Falling = true;
            }
        }
      }
           // Jump cut
        if (is_Fast_Falling)
        {
            if(fast_Fall_time >= move_Stats.Time_For_Upwards_Cancel)
            {
                VerticalVelocity += move_Stats.Gravity *move_Stats.Gavity_onRelease_Multiplayer  * Time.fixedDeltaTime;
            }
            else if(fast_Fall_time < move_Stats.Time_For_Upwards_Cancel)
            {
                VerticalVelocity = Mathf.Lerp(fast_Fall_Release_Speed,0f,(fast_Fall_time/move_Stats.Time_For_Upwards_Cancel));
            }
            fast_Fall_time += Time.fixedDeltaTime;
        }

        //Normal Gravity
        if(!isGrounded && !isJumping)
        {
            if (!is_Falling)
            {
                is_Falling = true;
            }
                VerticalVelocity += move_Stats.Gravity * Time.fixedDeltaTime;
        }
            //clamp fall speed
            VerticalVelocity = Mathf.Clamp(VerticalVelocity, -move_Stats.Max_Fall_Speed,50f);
            rb.linearVelocity = new Vector2(rb.linearVelocityX,VerticalVelocity);
    }
    #endregion

    #region Collision Checks
    private void GroundCheck()
    {
        Vector2 boxCastOrigin = new Vector2(feet_Col.bounds.center.x, feet_Col.bounds.min.y);
        Vector2 boxCastSize = new Vector2(feet_Col.bounds.size.x, move_Stats.GroundDetection_Ray_lenght);

        ground_Hit = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.down, move_Stats.GroundDetection_Ray_lenght, move_Stats.GroundLayer);

        if(ground_Hit.collider != null)
        {
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }

        #region  debug Visualization
        if (move_Stats.Debug_Show_isGrounded_Box)
        {
            Color rayColor;
            if (isGrounded)
            {
                print(isGrounded);
                rayColor = Color.green;
            }
            else 
            {
                print("is not grounded");
                rayColor = Color.red;
            }
            Debug.DrawRay(new Vector2(boxCastOrigin.x - boxCastSize.x /2, boxCastOrigin.y), Vector2.down * move_Stats.GroundDetection_Ray_lenght,rayColor);
            Debug.DrawRay(new Vector2(boxCastOrigin.x + boxCastSize.x /2, boxCastOrigin.y), Vector2.down * move_Stats.GroundDetection_Ray_lenght,rayColor);
            Debug.DrawRay(new Vector2(boxCastOrigin.x - boxCastSize.x /2, boxCastOrigin.y - move_Stats.GroundDetection_Ray_lenght), Vector2.right * boxCastSize.x,rayColor);
        }
        #endregion
    }   
    
    private void BumpedHead()
    {
        Vector2 boxCastOrigin = new Vector2(feet_Col.bounds.center.x, body_Col.bounds.max.y);
        Vector2 boxCastSize = new Vector2(feet_Col.bounds.size.x * move_Stats.Head_With, move_Stats.HeadDetection_Ray_Lenght);

        head_hit = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.up, move_Stats.HeadDetection_Ray_Lenght, move_Stats.GroundLayer);

        if(head_hit.collider != null)
        {
            bumped_head = true;
        }
        else
        {
            bumped_head = false;
        }

         #region  debug Visualization
        if (move_Stats.Debug_Show_HeadBump_Box)
        {
            float Head_With = move_Stats.Head_With;
            Color rayColor;

            if (bumped_head)
            {
                print("isbumped");
                rayColor = Color.green;
            }
            else 
            {
                print("is not bumped");
                rayColor = Color.red;
            }
            Debug.DrawRay(new Vector2(boxCastOrigin.x - boxCastSize.x /2 * Head_With, boxCastOrigin.y), Vector2.up * move_Stats.HeadDetection_Ray_Lenght,rayColor);
            Debug.DrawRay(new Vector2(boxCastOrigin.x + boxCastSize.x /2 * Head_With, boxCastOrigin.y), Vector2.up * move_Stats.HeadDetection_Ray_Lenght,rayColor);
            Debug.DrawRay(new Vector2(boxCastOrigin.x - boxCastSize.x /2 * Head_With, boxCastOrigin.y - move_Stats.HeadDetection_Ray_Lenght), Vector2.right * boxCastSize.x *Head_With,rayColor);
        }
        #endregion
    }  
    private void CollisionChecks()
    {
        GroundCheck();
        BumpedHead();
    }

    #endregion

    #region  Timers
    private void CountTimers()
    {
        jump_Buffer_Timer -= Time.deltaTime;

        if (!isGrounded)
        {
            coyote_Timer -= Time.deltaTime;
        }
        else
        {
            coyote_Timer = move_Stats.Jump_Coyote_Time;
        }
    }
    #endregion

    private void DrawJumpArc(float moveSpeed, Color gizmoColor)
    {
        Vector2 startPosition = new Vector2(feet_Col.bounds.center.x, feet_Col.bounds.min.y);
        Vector2 previousPosition = startPosition;
        float speed =0f;
        if (move_Stats.Draw_Right)
        {
            speed = moveSpeed;
        }
        else{speed = -moveSpeed;}
        Vector2 velocity = new Vector2(speed, move_Stats.Initial_Jump_Velocity);
        Gizmos.color = gizmoColor;

        float timeStep = 2 * move_Stats.Time_Till_JumpApex / move_Stats.arcResolution;

        for(int i = 0; i < move_Stats.Visualization_Steps; i++)
        {
            float simulationTime = i *timeStep;
            Vector2 displacement;
            Vector2 drawPoint;

            if(simulationTime < move_Stats.Time_Till_JumpApex)
            {
                displacement = velocity * simulationTime + 0.5f * new Vector2(0, move_Stats.Gravity) * simulationTime *simulationTime;
            }
            else if(simulationTime < move_Stats.Time_Till_JumpApex + move_Stats.ApexHangTime)
            {
                float apexTime = simulationTime - move_Stats.Time_Till_JumpApex;
                displacement = velocity * move_Stats.Time_Till_JumpApex + 0.5f * new Vector2(0, move_Stats.Gravity) * move_Stats.Time_Till_JumpApex * move_Stats.Time_Till_JumpApex;
                displacement += new Vector2(speed, 0) * apexTime;
            }
            else
            {
                float decendTime = simulationTime - (move_Stats.Time_Till_JumpApex + move_Stats.ApexHangTime);
                displacement = velocity * move_Stats.Time_Till_JumpApex + 0.5f * new Vector2(0, move_Stats.Gravity) * move_Stats.Time_Till_JumpApex * move_Stats.Time_Till_JumpApex;
                displacement += new Vector2(speed,0) * move_Stats.ApexHangTime;
                displacement += new Vector2(speed, 0) * decendTime + 0.5f * new Vector2(0, move_Stats.Gravity) * decendTime *decendTime;
            }

            drawPoint = startPosition + displacement;

            if (move_Stats.stop_On_collision)
            {
                RaycastHit2D hit = Physics2D.Raycast(previousPosition, drawPoint - previousPosition, Vector2.Distance(previousPosition, drawPoint), move_Stats.GroundLayer);
                if(hit.collider != null)
                {
                    Gizmos.DrawLine(previousPosition, hit.point);
                    break;
                }
            }

            Gizmos.DrawLine(previousPosition, drawPoint);
            previousPosition = drawPoint;
        }
    }   
}
