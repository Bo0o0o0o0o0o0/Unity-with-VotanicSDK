using UnityEngine;

public class ModelSpin : MonoBehaviour
{
    public Vector3 rotationSpeed = new Vector3(0, 30, 0);
    
    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime);
    }
    
    // 切换旋转状态
    public void ToggleRotation(bool rotate)
    {
        this.enabled = rotate;
    }
}