using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.IO;
using System.Text;
using GLTFast;
using System.Collections.Generic;

public class ShapEAPIClient : MonoBehaviour
{
    [Header("API Settings")]
    public string serverUrl = "http://192.168.0.201:8000";
    
    [Header("UI Reference")]
    public TestUIManager uiManager;
    
    [Header("Model Display Settings")]
    public Vector3 startPosition = new Vector3(0, 1, 3);
    public float modelSpacing = 2.5f; // 模型之间的间距
    public float modelScale = 1.0f;
    public Transform modelParent; // 可选：模型的父对象
    
    [Header("Debug")]
    public bool showLogs = true;
    
    private GltfImport gltfInstance;
    private List<GameObject> loadedModels = new List<GameObject>(); // 存储所有加载的模型
    private int modelCount = 0; // 已加载模型数量
    
    // 自定义CertificateHandler以绕过证书验证
    private class CustomCertificateHandler : CertificateHandler
    {
        protected override bool ValidateCertificate(byte[] certificateData)
        {
            return true;
        }
    }
    
    // Public methods for UI
    public void TestConnection()
    {
        if (showLogs) Debug.Log("Testing API connection...");
        StartCoroutine(TestAPIConnection());
    }
    
    public void TestGenerateRequest()
    {
        if (showLogs) Debug.Log("Testing generation request...");
        StartCoroutine(TestPostRequest());
    }
    
    public void GenerateModel(string prompt)
    {
        if (showLogs) Debug.Log($"Starting model generation: {prompt}");
        StartCoroutine(PostToShapeE(prompt));
    }
    
    // Test API connection
    IEnumerator TestAPIConnection()
    {
        string url = $"{serverUrl}/health";
        
        if (showLogs) Debug.Log($"Connecting to: {url}");
        
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            #if UNITY_2017_1_OR_NEWER
            request.certificateHandler = new CustomCertificateHandler();
            #endif
            
            request.timeout = 10;
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                string message = $"✅ API connection successful!\nServer response: {responseText}";
                
                Debug.Log(message);
                
                if (uiManager != null)
                {
                    UpdateUIStatus("API connected", true);
                }
            }
            else
            {
                string errorMessage = $"❌ API connection failed: {request.error}";
                Debug.LogError(errorMessage);
                
                if (uiManager != null)
                {
                    if (string.IsNullOrEmpty(request.error) || 
                        request.error.Contains("destination host") ||
                        request.error.Contains("Could not resolve") ||
                        request.error.Contains("Unable to connect"))
                    {
                        UpdateUIStatus("connection fail: Cannot connect to destination host", false);
                    }
                    else
                    {
                        UpdateUIStatus($"connection fail: {request.error}", false);
                    }
                }
            }
        }
    }
    
    // Test POST request
    IEnumerator TestPostRequest()
    {
        string url = $"{serverUrl}/generate";
        
        string jsonData = @"{
            ""prompt"": ""a chair"",
            ""steps"": 30,
            ""guidance_scale"": 15.0,
            ""simplify"": true
        }";
        
        if (showLogs) Debug.Log($"Sending to: {url}");
        if (showLogs) Debug.Log($"Request data: {jsonData}");
        
        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            #if UNITY_2017_1_OR_NEWER
            request.certificateHandler = new CustomCertificateHandler();
            #endif
            
            request.timeout = 180;
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                string message = $"✅ Generation request successful!\nResponse: {responseText}";
                
                Debug.Log(message);
                
                if (uiManager != null)
                {
                    UpdateUIStatus("generate request", true);
                }
            }
            else
            {
                string errorMessage = $"❌ Request generation failed: {request.error}";
                Debug.LogError(errorMessage);
                
                if (uiManager != null)
                {
                    UpdateUIStatus($"request fail: {request.error}", false);
                }
            }
        }
    }
    
    // Complete generation request
    IEnumerator PostToShapeE(string prompt)
    {
        string url = $"{serverUrl}/generate";
        
        string escapedPrompt = EscapeJsonString(prompt);
        
        string jsonData = $@"{{
            ""prompt"": ""{escapedPrompt}"",
            ""steps"": 30,
            ""guidance_scale"": 15.0,
            ""simplify"": true
        }}";
        
        Debug.Log($"🚀 Generating model: {prompt}");
        Debug.Log($"📤 Sending to: {url}");
        
        UpdateUIStatus($"Generating: {prompt}...", Color.yellow);
        
        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            #if UNITY_2017_1_OR_NEWER
            request.certificateHandler = new CustomCertificateHandler();
            #endif
            
            request.timeout = 180;
            
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                Debug.Log($"✅ Generation successful!\nResponse: {responseText}");
                
                ShapeEResponse response = null;
                bool parseSuccess = false;
                string parseError = "";
                
                try
                {
                    response = JsonUtility.FromJson<ShapeEResponse>(responseText);
                    parseSuccess = response != null && !string.IsNullOrEmpty(response.download_url);
                }
                catch (System.Exception e)
                {
                    parseSuccess = false;
                    parseError = e.Message;
                }
                
                if (!parseSuccess)
                {
                    Debug.LogWarning($"Could not parse response as JSON: {parseError}");
                    Debug.Log($"Raw response: {responseText}");
                    UpdateUIStatus($"Parse error: {parseError}", false);
                    yield break;
                }
                
                Debug.Log($"📦 Model generated!");
                Debug.Log($"   Model ID: {response.model_id}");
                Debug.Log($"   Download URL: {response.download_url}");
                
                UpdateUIStatus("Downloading model...", Color.yellow);
                
                // 计算新模型的位置（从右到左排列）
                Vector3 modelPosition = CalculateModelPosition();
                
                // 下载并显示模型
                yield return DownloadAndDisplayModel(response.download_url, prompt, modelPosition);
                
            }
            else
            {
                Debug.LogError($"❌ Generation failed: {request.error}");
                
                if (!string.IsNullOrEmpty(request.downloadHandler.text))
                {
                    Debug.LogError($"Error details: {request.downloadHandler.text}");
                }
                
                UpdateUIStatus($"Generation failed: {request.error}", false);
            }
        }
    }
    
    // 计算模型位置（从右到左排列）
    Vector3 CalculateModelPosition()
    {
        // 计算X轴偏移：每个新模型在右边（X轴正方向）
        float xOffset = modelCount * modelSpacing;
        return new Vector3(startPosition.x + xOffset, startPosition.y, startPosition.z);
    }
    
    // 下载并显示GLB模型
    IEnumerator DownloadAndDisplayModel(string downloadUrl, string prompt, Vector3 position)
    {
        Debug.Log($"📥 Loading model from: {downloadUrl}");
        
        // 创建新的GltfImport实例
        gltfInstance = new GltfImport();
        
        // 使用GLTFast异步加载
        var loadTask = gltfInstance.Load(downloadUrl);
        
        while (!loadTask.IsCompleted)
        {
            yield return null;
        }
        
        if (!loadTask.Result)
        {
            Debug.LogError("Failed to load GLB model");
            UpdateUIStatus("Failed to load model", false);
            yield break;
        }
        
        // 创建容器GameObject
        GameObject container = new GameObject($"Model_{prompt.Replace(" ", "_")}_{System.DateTime.Now:HHmmss}");
        container.transform.position = position;
        
        if (modelParent != null)
        {
            container.transform.SetParent(modelParent, false);
        }
        
        // 实例化模型到场景
        var instantiateTask = gltfInstance.InstantiateMainSceneAsync(container.transform);
        
        while (!instantiateTask.IsCompleted)
        {
            yield return null;
        }
        
        if (instantiateTask.Result)
        {
            // 1. 调整模型旋转：顺时针转90度（绕Y轴）
            container.transform.Rotate(0f, 90f, 0f, Space.World);
            
            // 2. 设置模型缩放
            container.transform.localScale = Vector3.one * modelScale;
            
            // 3. 添加交互组件
            AddModelComponents(container);
            
            // 4. 添加到模型列表并计数
            loadedModels.Add(container);
            modelCount++;
            
            Debug.Log($"🎉 Model loaded and displayed successfully!");
            Debug.Log($"   Position: {position}");
            Debug.Log($"   Total models: {modelCount}");
            
            UpdateUIStatus($"Model #{modelCount} loaded: {prompt}", Color.green);
        }
        else
        {
            Debug.LogError("Failed to instantiate model");
            Destroy(container);
            UpdateUIStatus("Failed to instantiate model", false);
        }
    }
    
    // 更新UI状态的辅助方法
    void UpdateUIStatus(string message, bool isSuccess)
    {
        if (uiManager != null)
        {
            uiManager.UpdateStatus(message, isSuccess);
        }
        Debug.Log($"Status: {message} (Success: {isSuccess})");
    }
    
    void UpdateUIStatus(string message, Color color)
    {
        if (uiManager != null)
        {
            var method = uiManager.GetType().GetMethod("UpdateStatus", new System.Type[] { typeof(string), typeof(Color) });
            if (method != null)
            {
                method.Invoke(uiManager, new object[] { message, color });
            }
            else
            {
                UpdateUIStatus(message, color == Color.green || color == Color.blue);
            }
        }
        Debug.Log($"Status: {message} (Color: {color})");
    }
    
    // 为模型添加有用的组件
    void AddModelComponents(GameObject modelContainer)
    {
        // 1. 添加旋转脚本（便于查看）- 现在使用调整后的旋转
        var spin = modelContainer.AddComponent<ModelSpin>();
        spin.rotationSpeed = new Vector3(0, 30, 0); // Y轴旋转
        
        // 2. 添加碰撞体（用于射线检测）
        var collider = modelContainer.AddComponent<BoxCollider>();
        
        // 3. 添加模型信息组件
        var modelInfo = modelContainer.AddComponent<ModelInfo>();
        modelInfo.creationTime = System.DateTime.Now;
        modelInfo.prompt = modelContainer.name;
        modelInfo.modelIndex = modelCount; // 记录模型序号
        
        Debug.Log("Added interactive components to model");
    }
    
    // 清理所有模型
    public void ClearAllModels()
    {
        foreach (var model in loadedModels)
        {
            if (model != null)
            {
                Destroy(model);
            }
        }
        
        loadedModels.Clear();
        modelCount = 0;
        Debug.Log($"Cleared all models. Total cleared: {loadedModels.Count}");
        
        UpdateUIStatus("All models cleared", true);
    }
    
    // 清理当前模型
    public void ClearCurrentModel()
    {
        if (loadedModels.Count > 0)
        {
            GameObject lastModel = loadedModels[loadedModels.Count - 1];
            if (lastModel != null)
            {
                Destroy(lastModel);
            }
            loadedModels.RemoveAt(loadedModels.Count - 1);
            modelCount = Mathf.Max(0, modelCount - 1);
            
            Debug.Log("Cleared last model");
            UpdateUIStatus($"Cleared model. Remaining: {modelCount}", true);
        }
        else
        {
            UpdateUIStatus("No models to clear", Color.yellow);
        }
    }
    
    // 重新排列所有模型（如果有模型被删除）
    public void RearrangeModels()
    {
        for (int i = 0; i < loadedModels.Count; i++)
        {
            if (loadedModels[i] != null)
            {
                float xOffset = i * modelSpacing;
                Vector3 newPosition = new Vector3(startPosition.x + xOffset, startPosition.y, startPosition.z);
                loadedModels[i].transform.position = newPosition;
            }
        }
        Debug.Log($"Rearranged {loadedModels.Count} models");
    }
    
    // 保存模型到本地文件
    public void SaveModelToFile(string filename = "generated_model.glb")
    {
        StartCoroutine(SaveCurrentModel(filename));
    }
    
    IEnumerator SaveCurrentModel(string filename)
    {
        if (loadedModels.Count == 0)
        {
            Debug.LogWarning("No model to save");
            UpdateUIStatus("No model to save", Color.yellow);
            yield break;
        }
        
        string savePath = Path.Combine(Application.persistentDataPath, filename);
        string info = $"Models saved at: {System.DateTime.Now}\nTotal models: {loadedModels.Count}";
        
        for (int i = 0; i < loadedModels.Count; i++)
        {
            if (loadedModels[i] != null)
            {
                info += $"\nModel {i + 1}: {loadedModels[i].name} at {loadedModels[i].transform.position}";
            }
        }
        
        File.WriteAllText(savePath.Replace(".glb", ".txt"), info);
        
        Debug.Log($"Model info saved to: {savePath}");
        
        UpdateUIStatus($"Saved info for {loadedModels.Count} models", true);
        
        yield return null;
    }
    
    // Helper method to escape JSON string
    private string EscapeJsonString(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        
        StringBuilder sb = new StringBuilder();
        foreach (char c in input)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '\"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }
    
    // JSON response data structure - 使用[Serializable]标记
    [System.Serializable]
    public class ShapeEResponse
    {
        public string model_id;
        public string filename;
        public string download_url;
        public int vertices;
        public int faces;
        public float file_size_kb;
        public float generation_time;
    }
}