using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.IO;

public class ShapEAPIClient : MonoBehaviour
{
    [Header("API Settings")]
    public string serverUrl = "http://127.0.0.1:8000";
    
    [Header("UI Reference")]
    public TestUIManager uiManager;
    
    [Header("Debug")]
    public bool showLogs = true;
    
    
    // 公开方法供UI调用
    public void TestConnection()
    {
        if (showLogs) Debug.Log("🔄 开始测试API连接...");
        StartCoroutine(TestAPIConnection());
    }
    
    public void TestGenerateRequest()
    {
        if (showLogs) Debug.Log("🔄 开始测试生成请求...");
        StartCoroutine(TestPostRequest());
    }
    
    // 实际发送生成请求
    public void GenerateModel(string prompt)
    {
        if (showLogs) Debug.Log($"🔄 开始生成模型: {prompt}");
        StartCoroutine(PostToShapeE(prompt));
    }
    
    // 测试API连接
    IEnumerator TestAPIConnection()
    {
        string url = $"{serverUrl}/";
        
        if (showLogs) Debug.Log($"📡 连接URL: {url}");
        
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                string message = $"✅ API连接成功！\n服务器响应: {responseText}";
                
                Debug.Log(message);
                
                // 更新UI
                if (uiManager != null)
                {
                    uiManager.UpdateStatus("API connected", true);
                }
            }
            else
            {
                string errorMessage = $"❌ API连接失败: {request.error}";
                Debug.LogError(errorMessage);
                
                // 更新UI
                if (uiManager != null)
                {
                    uiManager.UpdateStatus($"connection fail: {request.error}", false);
                }
            }
        }
    }
    
    // 测试POST请求
    IEnumerator TestPostRequest()
    {
        string url = $"{serverUrl}/generate";
        string jsonData = "{\"prompt\":\"a chair\"}";
        
        if (showLogs) Debug.Log($"📤 发送到: {url}");
        if (showLogs) Debug.Log($"📝 请求数据: {jsonData}");
        
        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                string message = $"✅ 生成请求成功！\n响应: {responseText}";
                
                Debug.Log(message);
                
                if (uiManager != null)
                {
                    uiManager.UpdateStatus("generate request", true);
                }
            }
            else
            {
                string errorMessage = $"❌ request generation fail: {request.error}";
                Debug.LogError(errorMessage);
                
                if (uiManager != null)
                {
                    uiManager.UpdateStatus($"request fail: {request.error}", false);
                }
            }
        }
    }
    
    // 完整的生成请求
    IEnumerator PostToShapeE(string prompt)
    {
        string url = $"{serverUrl}/generate";
        string jsonData = $"{{\"prompt\":\"{prompt}\"}}";
        
        Debug.Log($"🚀 生成模型: {prompt}");
        Debug.Log($"📤 发送到: {url}");
        
        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                byte[] responseData = request.downloadHandler.data;
                string responseText = System.Text.Encoding.UTF8.GetString(responseData);
                
                Debug.Log($"✅ 生成请求成功，数据长度: {responseData.Length}字节");
                
                // 保存文件（如果是glb文件）
                if (responseData.Length > 100) // 假设是二进制文件
                {
                    string savePath = Path.Combine(Application.persistentDataPath, "generated_model.glb");
                    File.WriteAllBytes(savePath, responseData);
                    Debug.Log($"💾 模型保存到: {savePath}");
                    
                    if (uiManager != null)
                    {
                        uiManager.UpdateStatus($"Model Generated", true);
                    }
                }
                else
                {
                    Debug.Log($"📄 text response: {responseText}");
                    
                    if (uiManager != null)
                    {
                        uiManager.UpdateStatus($"API response: {responseText}", true);
                    }
                }
            }
            else
            {
                Debug.LogError($"❌ generation fail: {request.error}");
                Debug.LogError($"详细错误: {request.downloadHandler.text}");
                
                if (uiManager != null)
                {
                    uiManager.UpdateStatus($"generation fail: {request.error}", false);
                }
            }
        }
    }
    
    
    
}