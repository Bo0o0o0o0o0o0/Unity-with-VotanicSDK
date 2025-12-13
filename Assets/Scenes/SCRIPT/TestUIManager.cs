using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TestUIManager : MonoBehaviour
{
    // 根据你的实际脚本名调整这里
    public ShapEAPIClient apiClient;  // 注意：是ShapEAPIClient（有e）
    public Button testConnectionButton;
    public Button testGenerateButton;
    public TMP_Text statusText;
    public TMP_InputField promptInputField; 
    
    void Start()
    {
        // 检查引用
        if (testConnectionButton != null)
        {
            testConnectionButton.onClick.AddListener(OnTestConnectionClick);
            Debug.Log("Test Connection按钮事件已连接");
        }
        
        if (testGenerateButton != null)
        {
            testGenerateButton.onClick.AddListener(OnTestGenerateClick);
            Debug.Log("Test Generate按钮事件已连接");
        }
        
        // 初始状态
        UpdateStatus("API Status: Ready");
    }
    
    void OnTestConnectionClick()
    {
            Debug.Log("Test Connection Button pressed");
            UpdateStatus("Testing connection...");
            
            if (apiClient != null)
            {
                apiClient.TestConnection();
            }
            else
            {
                UpdateStatus("Error: API Client not assigned", false);
                Debug.LogError("API Client未分配给TestUIManager");
            }
        }
        
        void OnTestGenerateClick()
        {
        Debug.Log("🔘 Generate按钮被点击");
        
        string prompt = ""; // 这里需要正确获取输入
        
        // 方法1：如果有输入框引用
        if (promptInputField != null && !string.IsNullOrWhiteSpace(promptInputField.text))
        {
            prompt = promptInputField.text.Trim();
            Debug.Log($"📝 使用输入框内容: {prompt}");
        }
        else
        {
            // 方法2：查找场景中的输入框
            var inputField = FindObjectOfType<TMP_InputField>();
            if (inputField != null && !string.IsNullOrWhiteSpace(inputField.text))
            {
                prompt = inputField.text.Trim();
                Debug.Log($"🔍 找到输入框内容: {prompt}");
            }
            else
            {
                // 方法3：使用默认值
                prompt = "a red cube";
                Debug.Log($"⚙️ 输入框为空，使用默认值: {prompt}");
            }
        }
        
        UpdateStatus($"Generating: {prompt}");
        
        if (apiClient != null)
        {
            // 确保调用正确的方法
            apiClient.GenerateModel(prompt); // 不是TestGenerateRequest()
        }
        else
        {
            Debug.LogError("❌ API Client未设置");
            UpdateStatus("错误: API Client未设置", false);
        }
    }
    
    public void UpdateStatus(string message, bool isSuccess = true)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = isSuccess ? Color.green : Color.red;
            Debug.Log($"UI状态更新: {message}");
        }
    }
    
}