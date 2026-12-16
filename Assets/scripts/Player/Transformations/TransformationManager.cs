using Unity.Tutorials.Editor;
using UnityEngine;

public class TransformationManager : MonoBehaviour
{   
    public InputManager inputManager;
    
    public int index = 0;
    private bool isOntime = true;
    public float cooldown;

    public bool isLow;
    public bool isMedium;
    public bool isHigh;
    // Update is called once per frame
    void Update()
    {
      indexMovment();

        switch (index)
        {
            case 0:
                isLow = true;
                isMedium = false;
                isHigh = false;
            break;

            case 1:
                isLow = false;
                isMedium = true;
                isHigh = false;
            break;

            case 2:
                isLow = false;
                isMedium = false;
                isHigh = true;
            break;
        }
    }


    private void indexMovment()
    {
       
        if (inputManager.isDown)
        {
            if (isOntime)
            {
                index--;
                isOntime = false;
                Invoke("Cooldown",cooldown);
            }
        
            
            
            inputManager.isDown = false;
            inputManager.isUp =false;
        }
       else if (inputManager.isUp)
        {
            if (isOntime)
            {
                index++;
                isOntime = false;
                Invoke("Cooldown",cooldown);
            }
           
            inputManager.isDown = false;
            inputManager.isUp =false;
        } 
        if(index < 0)
        {
            index = 2;
        } 
        if(index > 2)
    {
    index = 0;
    }
    
    }   

    private void Cooldown()
    {
       isOntime = true;
    }
}
