using UnityEngine;

public class EnemyCiontroller : MonoBehaviour
{
    //References
    public EnemyStats enemyStats;


    //health
    public int Health;

    void Awake()
    {
        Health = enemyStats.Inital_Health;
    }


    #region Health Manager
    public void TakeDamage(int Damage)
    {
        Health -= Damage;
       
        if(Health <= 0)
        {
            Destroy(gameObject);
        }
    }
    #endregion
}
