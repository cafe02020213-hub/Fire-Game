using System;
using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Mathematics.Geometry;
using UnityEditor.ShaderGraph;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.iOS;

public class PlayerMovment : MonoBehaviour
{
    [Header("References")]
    public PlayerMovmentStats move_Stats;
    [SerializeField] private Collider2D feet_Col;
    [SerializeField] private Collider2D body_Col;
    [SerializeField] private Animator animator;

    private Rigidbody2D rb;

    //Variables de movimiento
    public float HorizontalVelocity{get; private set;}
    private bool is_Facing_Right;

    //variables de deteccion de collisiones
    private RaycastHit2D ground_Hit;
    private RaycastHit2D head_hit;

    private RaycastHit2D wall_Hit;
    private RaycastHit2D Last_Wall_Hit;
    public bool isGrounded;
    private bool bumped_head;
    private bool is_Touching_Wall;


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

    //wall slide vars
    private  bool is_Wall_Sliding;
    private bool is_Wall_Slide_Falling;

    //Wall jump Vars
    private bool use_Wall_Jump_Move_Stats;
    private bool is_wall_jumping;
    private float wall_Jump_Time;
    private bool is_Wall_Jump_Fast_Falling;
    private bool is_Wall_Jump_Falling;
    private float wallJump_Fast_Fall_Time;
    private float wall_Jump_Fast_Fall_Release_Speed;

    private float wall_Jump_Post_Buffer_Time;

    private float wall_Jump_Apex_Point;
    private float Time_Past_Wall_Jump_Apex_Threshold;
    private bool is_past_Wall_Jump_Apex_Threshold;

    public float time_afterJumping = 0;

    //Dash vars
    private bool is_Dashing;
    private bool isAir_dashing;
    private float dash_Timer;
    private float Dash_onGround_Timer;
    private int number_of_Dashes_used;
    private  Vector2 dashDirection;
    private bool is_Dash_Fast_Falling;
    private float dash_Fast_Fall_Time;
    private float dash_Fast_Fall_Release_Speed;

    //variables de transformacio(esto solo es para el juego de phantom si quiero reutilizar el script sera mejor que borre esto)

    public TransformationManager transformationManager;
    private void Awake()
    {
        is_Facing_Right = true;
        rb = GetComponent<Rigidbody2D>();
    }
    private void Update()
    {
        CountTimers();
        JumpChecks();
        LandCheck();
        WallSlideCheck();
        WallJumpCeck();
        DashChecks();
    }

    private void FixedUpdate()
    {
        CollisionChecks();
        Jump();
        Fall();
        WallSlide();
        WallJump();
        Dash();

        if (isGrounded)
        {
            Move(move_Stats.Ground_Aceleration,move_Stats.Ground_Deceleration,InputManager.Movement);
        }
        else
        {
            //wall jumping
            if (use_Wall_Jump_Move_Stats)
            {
                Move(move_Stats.Wall_Jump_Aceleration, move_Stats.Wall_Jump_Deceleration,InputManager.Movement);
            }
            //air borne
            else
            {
                Move(move_Stats.Air_Aceleration,move_Stats.Air_Deceleration,InputManager.Movement);
            }
        }
   
        ApplyVelocity();
    }
    
    private void ApplyVelocity()
    {
        //clamp fall speed
        if (!is_Dashing)
        {
            VerticalVelocity = Mathf.Clamp(VerticalVelocity, -move_Stats.Max_Fall_Speed,50f);
        }

        else
        {
            VerticalVelocity = Mathf.Clamp(VerticalVelocity,-50f, 50f);
        }
     
            rb.linearVelocity = new Vector2(HorizontalVelocity,VerticalVelocity);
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

    #region Land/Fall
    private void LandCheck()
    {
         //Landed
       if((isJumping || is_Falling || is_Wall_Jump_Falling ||is_wall_jumping || is_Wall_Slide_Falling || is_Wall_Sliding || is_Dash_Fast_Falling ) && isGrounded && VerticalVelocity <= 0f)
        {
           resetJumpsValues();
           stopWallSlide();
           resetWallJumpValues();
           ResetDashes(); 

           number_of_jumps_used = 0;

           if(is_Dash_Fast_Falling && isGrounded)
            {
                Reset_Dash_Values();
                return;
            }

            Reset_Dash_Values();

            VerticalVelocity = Physics2D.gravity.y;
        }
   
    }
    
    private void Fall()
    {
        //Normal Gravity
        if(!isGrounded && !isJumping &&!is_Wall_Sliding && !is_wall_jumping && !is_Dashing && !is_Dash_Fast_Falling)
        {
            if (!is_Falling)
            {
                is_Falling = true;
            }
                VerticalVelocity += move_Stats.Gravity * Time.fixedDeltaTime;
        }
    }
   
   #endregion

    #region Movment

    private void Move( float aceleration, float deceleration, Vector2 moveInput)
    {
        if (!is_Dashing)
        {
           
            if(Mathf.Abs(moveInput.x) >= move_Stats.Movethreshold) //checamos si se quiere mover
            {
                animator.SetBool("isMoving", true);
                TurnCheck(moveInput);
                float targetVelocity = 0f;
                if (InputManager.isRuning)
                {
                    targetVelocity = moveInput.x * move_Stats.max_Run_Speed;
                }
                else{
                    targetVelocity = moveInput.x * move_Stats.max_Walk_Speed;
                }

                HorizontalVelocity = Mathf.Lerp(HorizontalVelocity, targetVelocity, aceleration * Time.fixedDeltaTime);
            }
        
            else if(Mathf.Abs(moveInput.x) < move_Stats.Movethreshold)
            {
                HorizontalVelocity = Mathf.Lerp(HorizontalVelocity,0f,deceleration * Time.fixedDeltaTime);
                animator.SetBool("isMoving", false);
            }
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
    
    private void resetJumpsValues()
    {
         isJumping = false;
         is_Falling = false;
         is_Fast_Falling = false;
         fast_Fall_time = 0f;
         isPast_Apex_Threshold = false; 
    }
    private void JumpChecks()
    {
        //jumped pressed
        if(InputManager.JumpWasPressed)
        {
            animator.SetBool("isJumping", true);
            if(is_Wall_Slide_Falling && wall_Jump_Post_Buffer_Time >= 0f)
            {
                return;
            }
            else if(is_Wall_Sliding || (is_Touching_Wall && !isGrounded))
            {
                return;
            }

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
                animator.SetBool("isJumping", true);
                is_Fast_Falling = true;
                fast_Fall_Release_Speed = VerticalVelocity;
            }
        }

        //double jump
        else if(jump_Buffer_Timer > 0f && (isJumping || is_wall_jumping || is_Wall_Slide_Falling || isAir_dashing || is_Dash_Fast_Falling) && !is_Touching_Wall && number_of_jumps_used < move_Stats.number_of_Jumps_allowed)
        {
            animator.SetBool("isJumping", true);
            is_Fast_Falling = false;
            InitiateJump(1);

            if (is_Dash_Fast_Falling)
            {
                is_Dash_Fast_Falling = false;
            }
        }

        // air jump after coyote
        else if (jump_Buffer_Timer > 0f && is_Falling && !is_Wall_Slide_Falling && number_of_jumps_used < move_Stats.number_of_Jumps_allowed -1)
        {
             animator.SetBool("isJumping", true);
            InitiateJump(2);
            is_Fast_Falling = false;
        }
    }

    public void InitiateJump(int _number_of_jumps_used)
    {
        animator.SetBool("isJumping", true);
        if (!isJumping)
        {
            isJumping = true;
        }
        
        resetWallJumpValues();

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
                else if(!is_Fast_Falling)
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

        
           
    }
    #endregion

    #region  Wall slide

    private void WallSlideCheck()
    {
        if (is_Touching_Wall && !isGrounded && !is_Dashing && move_Stats.can_Wall_Slide)
        {
            if(VerticalVelocity < 0f && !is_Wall_Sliding)
            {
                resetJumpsValues();
                resetWallJumpValues();
                Reset_Dash_Values();
                if (move_Stats.Reset_Dash_On_Wall_Slide)
                {
                    number_of_Dashes_used = 0;
                }
                is_Wall_Slide_Falling = false;
                is_Wall_Sliding = true;

                if (move_Stats.reset_Jumps_On_Wall_slide)
                {
                    number_of_jumps_used = 0;
                }
            }
        }
        else if(is_Wall_Sliding && !is_Touching_Wall && !isGrounded && !is_Wall_Slide_Falling)
        {
            is_Wall_Slide_Falling = true;
            stopWallSlide();
        }
        else
        {
            stopWallSlide();
        }
    }

    private void stopWallSlide()
    {
        if (is_Wall_Sliding)
        {
            number_of_jumps_used++;

            is_Wall_Sliding = false;
        }
    }

    private void WallSlide()
    {
        if (is_Wall_Sliding)
        {
            VerticalVelocity = Mathf.Lerp(VerticalVelocity, -move_Stats.Wall_Slide_Speed, move_Stats.Wall_Slide_deceleration_speed *Time.fixedDeltaTime);
        }
    }


    #endregion
    
    #region  Wall Jump

    private void WallJumpCeck()
    {
        if (Should_Apply_Post_Wall_Jump_buffer())
        {
            wall_Jump_Post_Buffer_Time = move_Stats.Wall_Jump_Post_Buffer_Time;
        }

        //wall jump fast falling
        if(InputManager.JumpWasReleased && !is_Wall_Sliding && !is_Touching_Wall && is_wall_jumping)
        {
            if(VerticalVelocity > 0f)
            {
                if (is_past_Wall_Jump_Apex_Threshold)
                {
                    is_past_Wall_Jump_Apex_Threshold = false;
                    is_Wall_Jump_Fast_Falling = true;
                    wallJump_Fast_Fall_Time = move_Stats.Time_For_Upwards_Cancel;

                    VerticalVelocity = 0f;
                }
                else
                {
                    is_Wall_Jump_Fast_Falling = true;
                    wall_Jump_Fast_Fall_Release_Speed = VerticalVelocity;
                }
            }
        }

        if(InputManager.JumpWasPressed && wall_Jump_Post_Buffer_Time > 0f && move_Stats.Can_Wall_Jump)
        {
            InitiateWallJump(); 
        }
    }

    private void InitiateWallJump()
    {
        if (!is_wall_jumping)
        {
            is_wall_jumping = true;
            use_Wall_Jump_Move_Stats = true;
        }

        stopWallSlide();
        resetJumpsValues();
        wall_Jump_Time = 0f;

        VerticalVelocity = move_Stats.Initial_Wall_Jump_Velocity;

        int direction_multiplaier = 0;
        Vector2 hitPoint = Last_Wall_Hit.collider.ClosestPoint(body_Col.bounds.center);

        if(hitPoint.x > transform.position.x)
        {
            direction_multiplaier =-1;
        }
        else
        {
            direction_multiplaier =1;
        }

        HorizontalVelocity = Mathf.Abs(move_Stats.Wall_Jump_Direction.x) * direction_multiplaier;
    }
    private void WallJump()
    {// aplicamos wall jump gravity
        if (is_wall_jumping)
        {
            //tiempo para quietar los wall jump controls
            wall_Jump_Time += Time.fixedDeltaTime;
            if(wall_Jump_Time > move_Stats.Time_Till_JumpApex)
            {
                use_Wall_Jump_Move_Stats = false;
            }
            
            //hit head
            if(bumped_head)
            {
                is_Wall_Jump_Fast_Falling = true;
                use_Wall_Jump_Move_Stats = false;
            }

            //gravedad al decender
            if(VerticalVelocity >= 0f)
            {
                //Apex Controls
                wall_Jump_Apex_Point = Mathf.InverseLerp(move_Stats.Wall_Jump_Direction.y,0f,VerticalVelocity);

                if(wall_Jump_Apex_Point > move_Stats.ApexThreshold)
                {
                    if (!isPast_Apex_Threshold)
                    {
                        is_past_Wall_Jump_Apex_Threshold = true;
                        Time_Past_Wall_Jump_Apex_Threshold = 0f;
                    }

                    if (is_past_Wall_Jump_Apex_Threshold)
                    {
                        Time_Past_Wall_Jump_Apex_Threshold += Time.fixedDeltaTime;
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
             //Gravity in Ascending but not past apex threshold
             else if(!is_Wall_Jump_Fast_Falling)
                {
                    VerticalVelocity += move_Stats.Wall_Jump_Gravity * Time.fixedDeltaTime;

                    if (is_past_Wall_Jump_Apex_Threshold)
                    {
                        is_past_Wall_Jump_Apex_Threshold = false;
                    }
                }
            }
            //Gravity on decending
            else if (!is_Wall_Jump_Fast_Falling)
            {
                VerticalVelocity += move_Stats.Wall_Jump_Gravity * Time.fixedDeltaTime;
            }

            else if(VerticalVelocity < 0f)
            {
                if (!is_Wall_Jump_Falling)
                {
                    is_Wall_Jump_Falling = true;
                }
            }
        }
        //Handle wall jump cut time
        if (is_Wall_Jump_Fast_Falling)
        {
            if(wallJump_Fast_Fall_Time >= move_Stats.Time_For_Upwards_Cancel)
            {
                VerticalVelocity +=  move_Stats.Wall_Jump_Gravity * move_Stats.Wall_Jump_Gravity_On_Release_Multiplier * Time.fixedDeltaTime;
            }
            else if(wallJump_Fast_Fall_Time < move_Stats.Time_For_Upwards_Cancel)
            {
                VerticalVelocity = Mathf.Lerp(wall_Jump_Fast_Fall_Release_Speed,0f, (wallJump_Fast_Fall_Time / move_Stats.Time_For_Upwards_Cancel));
            }
            wallJump_Fast_Fall_Time += Time.fixedDeltaTime;
        }
    }

    private bool Should_Apply_Post_Wall_Jump_buffer()
    {
        if(!isGrounded && (is_Touching_Wall || is_Wall_Sliding))
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    private void resetWallJumpValues()
    {
        is_Wall_Slide_Falling = false;
        use_Wall_Jump_Move_Stats = false;
        is_wall_jumping = false;
        is_Wall_Jump_Fast_Falling = false;
        is_Wall_Jump_Falling = false;
        is_past_Wall_Jump_Apex_Threshold = false;

        wallJump_Fast_Fall_Time = 0f;
        wall_Jump_Time = 0f;
    }
    #endregion

    #region Dash
    private void DashChecks()
    {
        if(InputManager.first_Ability_Was_Pressed && move_Stats.can_Dash) // si lo quiero reutilizar tengo que quitar el transformation manager por que es solo para phantom
        {
           
            // ground Dash
            if(isGrounded && Dash_onGround_Timer < 0 && !is_Dashing)
            {
                InitiateDash();
            }

            //air Dash
            else if(!isGrounded && !is_Dashing && number_of_Dashes_used < move_Stats.Number_Of_Dashes)
            {
                isAir_dashing = true;
                InitiateDash();

                //aqui nos aseguramos de no quitarles jumps si salen del wall slide con un Dash
                if(wall_Jump_Post_Buffer_Time > 0f)
                {
                    number_of_jumps_used--;
                    if(number_of_jumps_used < 0f)
                    {
                        number_of_jumps_used = 0;
                    }
                }
            }
        }
    }
    private void InitiateDash()
    {
        if (transformationManager.isLow)
        {
            animator.SetBool("isRolling", true);  
        }
        else
        {
            animator.SetBool("isDashing", true);           
        }
        dashDirection = InputManager.Movement;

        Vector2 closestDirection = Vector2.zero;
        float minDistance = Vector2.Distance(dashDirection , move_Stats.DashDirections[0]);

        for( int i = 0; i < move_Stats.DashDirections.Length; i++)
        {
            if(dashDirection == move_Stats.DashDirections[i]) 
            {
                closestDirection = dashDirection;
                break;
            }

            float Distance = Vector2.Distance(dashDirection, move_Stats.DashDirections[i]);

            //check if the direction is diagonal to aplly a bias
            bool isdiagonal = (Mathf.Abs(move_Stats.DashDirections[i].x) == 1 && Mathf.Abs(move_Stats.DashDirections[i].y) ==1);
            if (isdiagonal)
            {
                Distance -= move_Stats.Dash_Diagonal_bias;
               print(isdiagonal);
            }
            else if(Distance < minDistance)
            {
                minDistance = Distance;
                closestDirection = move_Stats.DashDirections[i];
            }
            
        }

        //direction with no Input or in low mode(phantom proyect)
        if(closestDirection == Vector2.zero || transformationManager.isLow ) //el transform manager solo jala en phantom
        {
            if (is_Facing_Right)
            {
                closestDirection = Vector2.right;
            }
            else
            {
                closestDirection = Vector2.left;
            }
        }

        dashDirection = closestDirection;
        number_of_Dashes_used++;
        is_Dashing = true;
        dash_Timer = 0f;
        Dash_onGround_Timer = move_Stats.Time_Btw_Dashes_OnGround;

        resetJumpsValues();
        resetWallJumpValues();
        stopWallSlide();
    }
    private void Dash()
    {
        if (is_Dashing)
        {
            //stop dash after the timer
            dash_Timer += Time.fixedDeltaTime;
            if(dash_Timer >= move_Stats.Dash_Time)
            {
                animator.SetBool("isDashing", false);
                animator.SetBool("isRolling", false);  
                if (isGrounded)
                {
                    ResetDashes();
                }

                isAir_dashing = false;
                is_Dashing = false;

                if(!isJumping && !is_wall_jumping)
                {
                    dash_Fast_Fall_Time = 0f;
                    dash_Fast_Fall_Release_Speed = VerticalVelocity;

                    if (!isGrounded)
                    {
                        is_Dash_Fast_Falling = true;
                    }
                }
                return;
            }
            HorizontalVelocity = move_Stats.DashSpeed *dashDirection.x;

            if(dashDirection.y !=0f || isAir_dashing)
            {
                VerticalVelocity = move_Stats.DashSpeed *dashDirection.y;
            }
        }

        //Handle Dash Cut Time
        else if (is_Dash_Fast_Falling)
        {
            if(VerticalVelocity > 0f)
            {
                if(dash_Fast_Fall_Time < move_Stats.Dash_Time_For_Upwards_Cancel)
                {
                    VerticalVelocity = Mathf.Lerp(dash_Fast_Fall_Release_Speed,0f,(dash_Fast_Fall_Time / move_Stats.Dash_Time_For_Upwards_Cancel));
                }
                else if(dash_Fast_Fall_Time >= move_Stats.Dash_Time_For_Upwards_Cancel)
                {
                    VerticalVelocity += move_Stats.Gravity *move_Stats.Dash_Gravity_On_Release_Multiplier *Time.fixedDeltaTime;
                }

                dash_Fast_Fall_Time += Time.fixedDeltaTime;
            }

            else
            {
                VerticalVelocity += move_Stats.Gravity * move_Stats.Dash_Gravity_On_Release_Multiplier * Time.fixedDeltaTime;
            }
        }

    }


    private void Reset_Dash_Values()
    {
        is_Dash_Fast_Falling = false;
        Dash_onGround_Timer = -0.01f;
    }
    private void ResetDashes()
    {
        number_of_Dashes_used = 0;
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

            if (time_afterJumping > 0.2)
            {
                animator.SetBool("isJumping", false);
            }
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

    private void isTouchingWall()
    {
        float origin_End_Point = 0f;
        if (is_Facing_Right)
        {
            origin_End_Point = body_Col.bounds.max.x;
        }
        else
        {
            origin_End_Point = body_Col.bounds.min.x;
        }
    
        float adjustedHeigh = body_Col.bounds.size.y * move_Stats.Wall_Detection_Ray_Heigh_Multiplaier;

        Vector2 boxCastOrigin = new Vector2(origin_End_Point, body_Col.bounds.center.y);
        Vector2 boxCastSize = new Vector2(move_Stats.Wall_Detection_Ray_Lenght, adjustedHeigh);

        wall_Hit = Physics2D.BoxCast(boxCastOrigin,boxCastSize,0f, transform.right, move_Stats.Wall_Detection_Ray_Lenght, move_Stats.GroundLayer);
        if(wall_Hit.collider != null)
        {
            Last_Wall_Hit = wall_Hit;
            is_Touching_Wall = true;
            animator.SetBool("isJumping", false);
            animator.SetBool("isWallsliding", true);
        }
        else
        {
            is_Touching_Wall = false;
             animator.SetBool("isWallsliding", false);
        }

        #region Debug Visualization
        if (move_Stats.Debug_show_Wall_hitbox)
        {
            Color rayColor;
            if (is_Touching_Wall)
            {
                rayColor = Color.green;
            }
            else
            {
                rayColor = Color.red;
            }

            Vector2 boxBottomLeft = new Vector2(boxCastOrigin.x - boxCastSize.x / 2, boxCastOrigin.y - boxCastSize.y / 2);
            Vector2 boxBottomRight = new Vector2(boxCastOrigin.x + boxCastSize.x / 2, boxCastSize.y - boxCastOrigin.y / 2);
            Vector2 boxTopLeft = new Vector2(boxCastOrigin.x - boxCastSize.x /2, boxCastOrigin.y + boxCastSize.y/2);
            Vector2 boxTopRight = new(boxCastOrigin.x +boxCastSize.x/ 2, boxCastOrigin.y + boxCastSize.y /2);

            Debug.DrawLine(boxBottomLeft, boxBottomRight, rayColor);
            Debug.DrawLine(boxBottomRight, boxTopRight, rayColor);
            Debug.DrawLine(boxTopRight, boxTopLeft, rayColor);
            Debug.DrawLine(boxTopLeft, boxBottomLeft, rayColor); 
        #endregion
        }
    }
    private void CollisionChecks()
    {
        GroundCheck();
        BumpedHead();
        isTouchingWall();
    }

    #endregion

    #region  Timers
    private void CountTimers()
    {
        //Jump buffer
        jump_Buffer_Timer -= Time.deltaTime;

        //jump coyote time
        if (!isGrounded)
        {
            coyote_Timer -= Time.deltaTime;
        }
        else
        {
            coyote_Timer = move_Stats.Jump_Coyote_Time;
        }
        //wall jump buffer time
        if (!Should_Apply_Post_Wall_Jump_buffer())
        {
            wall_Jump_Post_Buffer_Time -= Time.deltaTime;
        }
        //Dash timer
        if (isGrounded)
        {
            Dash_onGround_Timer -=Time.deltaTime;
            time_afterJumping = 0;
        }

        else
        {
            time_afterJumping += Time.deltaTime;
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
