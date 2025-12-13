using UnityEngine;

public class ModelInfo : MonoBehaviour
{
    public System.DateTime creationTime;
    public string prompt;
    public string modelId;
    public int modelIndex;
    
    void Start()
    {
        Debug.Log($"Model #{modelIndex + 1} created at: {creationTime}");
        if (!string.IsNullOrEmpty(prompt))
        {
            Debug.Log($"Model prompt: {prompt}");
        }
    }
}