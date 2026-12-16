using UnityEngine;

public class TransformationScript : MonoBehaviour
{
    public TransformationManager transformationManager;
    public PlayerMovment playerMovment;
    public PlayerMovmentStats[] transformations;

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
    }





    #region  apperance and mobility transformation
    private void LowTransformation()
    {
        playerMovment.move_Stats = transformations[0];
        
    }
    private void mediumTransformation()
    {
        playerMovment.move_Stats = transformations[1];
    }

    private void HighTransformation()
    {
        playerMovment.move_Stats = transformations[2];
    }

    #endregion
}
