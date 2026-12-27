using UnityEngine;
using UnityEngine.TextCore.Text;

public class fireball : MonoBehaviour
{
    public float speed;
    public int damage;

    // Update is called once per frame
    void Update()
    {
          transform.position += transform.right *Time.deltaTime * speed;    
        
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.tag == "Enemy")
        {
           collision.GetComponent<EnemyCiontroller>().TakeDamage(damage);

           Destroy(gameObject);
        }
        
    }
   
}
