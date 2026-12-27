
//aqui manejamos los distintos cambios entre transforaciones a excepcion de los dashes y el roll

using System.Collections;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public class TransformationScript : MonoBehaviour
{
    [Header("references")]
    //references
    public TransformationManager transformationManager;
    public PlayerMovment playerMovment;
    public PlayerMovmentStats[] transformations;
    [SerializeField] private  Transform player;
    public Vector2 lastDirection;
    [SerializeField] private Animator animator;


    public readonly Vector2[] InputDirections = new Vector2[]{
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

    //crouch vars
    private bool isCrouching = false;
    
    [Header("Wall placement")]
    private bool canPlaceWall = true;
    public float wall_placement_cooldown = 10;
    [SerializeField] private GameObject WallPrefab;
    private Transform SelectedWallSpawner;
    [SerializeField] private Transform UpWallSpawner;
    [SerializeField] private Transform DownWallSpawner;
    [SerializeField] private Transform RightWallSpawner;
    [SerializeField] private Transform groundSpawner;
    [SerializeField]private float Seconds_until_the_wall_gets_destroyed;


    [Header("melee")]
    //mele attack vars
    private bool canAtack = true;
    private float timebtwAtacks;
    [SerializeField] private float startTimebtwAttacks;
    [SerializeField] private Transform actualAtackTransform;
    [SerializeField] private Transform sideAtack;
     [SerializeField] private Transform downAack;
    [SerializeField] private Transform upAtack;
    [SerializeField] private float attackRange;
    [SerializeField] private LayerMask attackableLayer;

    public int Damage;
    

    //long atack var
    private bool canDoLongAtack = true;
    public GameObject projectileprefab;
     private float LongAtackcooldown;
    public float LongAtackStartCooldown;

     void Update()
    {
        if (transformationManager.isLow)
        {
            LowTransformation();
        }

        else if(transformationManager.isMedium)
        {
            mediumTransformation();
        }

        else if (transformationManager.isHigh)
        {
            HighTransformation();
        }
    
        countdowns();
    }





    #region  apperance and mobility transformation
    private void LowTransformation()
    {
        playerMovment.move_Stats = transformations[0];
        crouchCheck();
        animator.SetBool("isLow", true);
        animator.SetBool("isMid", false);
        animator.SetBool("isHigh", false); 
        
    }
    private void mediumTransformation()
    {
        playerMovment.move_Stats = transformations[1];
        wallPlacemntCheck();
        animator.SetBool("isLow", false);
        animator.SetBool("isMid", true);
        animator.SetBool("isHigh", false); 

    }

    private void HighTransformation()
    {
        playerMovment.move_Stats = transformations[2];
        LongAtackCeck();
        MeleAttackCheck();
        animator.SetBool("isLow", false);
        animator.SetBool("isMid", false);
        animator.SetBool("isHigh", true); 
    }

    #endregion

    #region crouch
    private void crouchCheck()
    {
        if (InputManager.second_Ability_Was_Pressed)
        {
            if (!isCrouching)
            {
                print("isCrouching");
                animator.SetBool("isCrouching", true);    
                isCrouching = true;
            }
            else
            {
                print("is not crouching");
                animator.SetBool("isCrouching", false); 
                isCrouching = false;
            }
        }
    }
    #endregion

    #region wallPlacement
    private void wallPlacemntCheck()
    {
        if(InputManager.second_Ability_Was_Pressed && canPlaceWall)
        {
            InitiateWallPlacement();
            canPlaceWall = false;
        }
    }

    private void InitiateWallPlacement()
    {
        
        //decidiendo lado y rotacion
        for(int i = 0;i < InputDirections.Length; i++)
        {
            if(InputManager.Movement == InputDirections[i])
            {
                lastDirection = InputManager.Movement;
                break;
            }
        }

        if(lastDirection.y > 0)
        {
            SelectedWallSpawner = UpWallSpawner;
            WallPlacement();
        }
        else if(lastDirection.y < 0 || lastDirection == Vector2.zero)
        {
            SelectedWallSpawner = DownWallSpawner;
            playerMovment.InitiateJump(0);
            Invoke("WallPlacement",0.2f);
        }

        else  if(lastDirection.x != 0 && playerMovment.isGrounded && lastDirection.y == 0)
        {
            SelectedWallSpawner = groundSpawner;
            print("ground");
            WallPlacement();
        }
        else
        {
            
            SelectedWallSpawner = RightWallSpawner;
            WallPlacement();
        }
    
    }
   
   private void WallPlacement()
    {
       GameObject wall = Instantiate(WallPrefab,SelectedWallSpawner.position, quaternion.identity);
       wall.name = "wall";
       if(lastDirection.y > 0 || lastDirection.y < 0 || lastDirection == Vector2.zero)
        {
            wall.transform.Rotate(0,0,90);
        }

       StartCoroutine(DestroyWall(wall));

    }
    
    private IEnumerator DestroyWall(GameObject wall)
    {
        yield return new WaitForSeconds (Seconds_until_the_wall_gets_destroyed);
        Destroy(wall);
        Invoke("restartWallPlacement",5);
    }
    
    #endregion

    #region range atack
    private void LongAtackCeck()
    {
        if(InputManager.second_Ability_Was_Pressed && canDoLongAtack)
        {
            InitiateLongAtack();
        }
    }

    private void InitiateLongAtack()
    {
        animator.SetBool("isFireball", true);    
        canDoLongAtack = false;
        Invoke("LongAtack", 1f);
     

        Instantiate(projectileprefab,sideAtack.position,transform.rotation);
    }

    private void LongAtack()
    {
          animator.SetBool("isFireball", false);   
    
    }
    #endregion

    #region melee atack
    private void MeleAttackCheck()
    {
        if(InputManager.first_Ability_Was_Pressed && canAtack)
        {
            InitiateMeleAtack();
        }
    }

    private void InitiateMeleAtack()
    {
        //deciding side of attack
         for(int i = 0;i < InputDirections.Length; i++)
        {
            if(InputManager.Movement == InputDirections[i])
            {
                lastDirection = InputManager.Movement;
                break;
            }
        }

         if(lastDirection.y > 0)
        {
            actualAtackTransform = upAtack;
            animator.SetBool("isUpAttacking", true); 
            meleeAtack();
        }
        else if(lastDirection.y < 0)
        {
            actualAtackTransform = downAack;
            animator.SetBool("isDownAttack", true); 
            meleeAtack();
        }
        else if(lastDirection.x != 0 || lastDirection == Vector2.zero)
        {
            actualAtackTransform = sideAtack;
            animator.SetBool("isSideAttacking", true);     
            meleeAtack();
        }
    }

    private void meleeAtack()
    {
        //creating the atack area
        Collider2D[] enemiesToDamage = Physics2D.OverlapCircleAll(actualAtackTransform.position, attackRange ,attackableLayer);
        
        foreach (Collider2D enemyGameObject in enemiesToDamage)
        {
            enemyGameObject.GetComponent <EnemyCiontroller>().TakeDamage(Damage);
        }
        Invoke("StopAnimations",0.3f);
    }
    private void StopAnimations()
    {
        animator.SetBool("isSideAttacking", false);
        animator.SetBool("isUpAttacking", false); 
        animator.SetBool("isDownAttack", false); 
    }
    #endregion

    #region  Timers
    private void countdowns()
    {
        // wall placement ccooldowns
        if (!canPlaceWall && wall_placement_cooldown >= 0)
        {
            wall_placement_cooldown -= Time.deltaTime;
        }
        if (wall_placement_cooldown <= 0)
        {
            canPlaceWall =true;
            wall_placement_cooldown = 10;
        }

        //melee atack cooldown

        if( !canAtack && timebtwAtacks >= 0)
        {
            timebtwAtacks -= Time.deltaTime;
        }
        else if(timebtwAtacks <= 0f)
        {
            timebtwAtacks = startTimebtwAttacks;
            canAtack = true;
        }
        if(!canDoLongAtack && LongAtackcooldown > 0)
        {
            LongAtackcooldown -=Time.deltaTime;
        }
         else if(LongAtackcooldown <= 0f)
        {
            LongAtackcooldown = LongAtackStartCooldown;
            canDoLongAtack = true;
        }
    }
    #endregion

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(actualAtackTransform.position, attackRange);
    }
}
