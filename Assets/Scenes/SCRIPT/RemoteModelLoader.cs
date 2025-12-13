using UnityEngine;
using GLTFast;
using System.Collections;
using System.Threading.Tasks;

public class RemoteModelLoader : MonoBehaviour
{
    [Header("Server Configuration")]
    public string serverBaseUrl = "http://192.168.0.201:8000";
    
    [Header("Model Settings")]
    public Vector3 spawnPosition = new Vector3(0, 1, 3);
    public float modelScale = 1.0f;
    
    [Header("UI References - Drag from Hierarchy")]
    public UnityEngine.UI.InputField promptInputField;  // 文字输入框
    public UnityEngine.UI.Button generateButton;        // 生成按钮
    public UnityEngine.UI.Text statusText;              // 状态显示
    
    private GltfImport gltfInstance;
    
    void Start()
    {
        Debug.Log("RemoteModelLoader started");
        
        // 设置按钮点击事件
        if (generateButton != null)
        {
            generateButton.onClick.AddListener(OnGenerateButtonClick);
            Debug.Log("Generate button event attached");
        }
        else
        {
            Debug.LogWarning("Generate button not assigned in Inspector");
        }
        
        // 初始状态
        UpdateStatus("Ready - Enter prompt and click Generate", Color.white);
    }
    
    // 按钮点击事件处理
    void OnGenerateButtonClick()
    {
        if (promptInputField != null && !string.IsNullOrEmpty(promptInputField.text))
        {
            string prompt = promptInputField.text;
            Debug.Log($"Generate button clicked with prompt: '{prompt}'");
            GenerateNewModel(prompt);
        }
        else
        {
            UpdateStatus("Please enter a prompt first", Color.yellow);
            Debug.LogWarning("No prompt entered");
        }
    }
    
    // 生成新模型（现在由UI按钮触发）
    public void GenerateNewModel(string prompt)
    {
        StartCoroutine(GenerateAndLoadCoroutine(prompt));
    }
    
    IEnumerator GenerateAndLoadCoroutine(string prompt)
    {
        UpdateStatus($"Generating: '{prompt}'...", Color.yellow);
        Debug.Log($"Starting generation: '{prompt}'");
        
        // 准备请求数据
        var requestData = new GenerationRequest
        {
            prompt = prompt,
            steps = 32,
            guidance_scale = 12.0f,
            simplify = true
        };
        
        string jsonData = JsonUtility.ToJson(requestData);
        string generateUrl = $"{serverBaseUrl}/generate";
        
        Debug.Log($"Sending request to: {generateUrl}");
        Debug.Log($"Request data: {jsonData}");
        
        // 发送生成请求
        using (var webRequest = new UnityEngine.Networking.UnityWebRequest(generateUrl, "POST"))
        {
            byte[] jsonToSend = System.Text.Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(jsonToSend);
            webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            
            webRequest.timeout = 180;
            
            UpdateStatus("Waiting for AI generation...", Color.yellow);
            yield return webRequest.SendWebRequest();
            
            if (webRequest.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                UpdateStatus($"Generation failed: {webRequest.error}", Color.red);
                Debug.LogError($"Request failed: {webRequest.error}");
                if (!string.IsNullOrEmpty(webRequest.downloadHandler.text))
                {
                    Debug.LogError($"Response: {webRequest.downloadHandler.text}");
                }
                yield break;
            }
            
            // 解析响应
            string responseText = webRequest.downloadHandler.text;
            Debug.Log($"Generation successful! Response: {responseText}");
            
            GenerationResponse response = null;
            bool parseSuccess = false;
            
            try
            {
                response = JsonUtility.FromJson<GenerationResponse>(responseText);
                parseSuccess = response != null;
            }
            catch (System.Exception e)
            {
                UpdateStatus($"Parse error: {e.Message}", Color.red);
                Debug.LogError($"JSON parse error: {e.Message}");
                parseSuccess = false;
            }
            
            if (!parseSuccess || response == null)
            {
                UpdateStatus("Failed to parse response", Color.red);
                yield break;
            }
            
            UpdateStatus($"Model generated! Loading...", Color.green);
            Debug.Log($"Model info - ID: {response.model_id}, URL: {response.download_url}");
            
            // 等待文件就绪
            yield return new WaitForSeconds(1f);
            
            // 加载模型
            yield return LoadModelFromUrl(response.download_url);
            
            UpdateStatus($"Success! Model loaded: {prompt}", Color.green);
        }
    }
    
    IEnumerator LoadModelFromUrl(string modelUrl)
    {
        UpdateStatus("Downloading model...", Color.yellow);
        Debug.Log($"Loading model from URL: {modelUrl}");
        
        gltfInstance = new GltfImport();
        
        Task<bool> loadTask = gltfInstance.Load(modelUrl);
        
        while (!loadTask.IsCompleted)
        {
            yield return null;
        }
        
        if (!loadTask.Result)
        {
            UpdateStatus("Model download failed", Color.red);
            Debug.LogError($"Failed to load model from URL: {modelUrl}");
            yield break;
        }
        
        UpdateStatus("Instantiating model in scene...", Color.yellow);
        
        // 创建容器
        GameObject container = new GameObject($"Model_{System.DateTime.Now:HHmmss}");
        container.transform.position = spawnPosition;
        
        Task<bool> instantiateTask = gltfInstance.InstantiateMainSceneAsync(container.transform);
        while (!instantiateTask.IsCompleted)
        {
            yield return null;
        }
        
        if (instantiateTask.Result)
        {
            UpdateStatus("Model instantiated successfully!", Color.green);
            container.transform.localScale = Vector3.one * modelScale;
            
            // 添加旋转以便查看
            container.AddComponent<SimpleSpin>().speed = 15f;
            
            // 添加碰撞体以便交互
            container.AddComponent<BoxCollider>();
            
            Debug.Log($"Model successfully loaded and instantiated: {container.name}");
        }
        else
        {
            UpdateStatus("Model instantiation failed", Color.red);
            Debug.LogError("Failed to instantiate model");
            Destroy(container);
        }
    }
    
    // 更新UI状态
    void UpdateStatus(string message, Color color)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = color;
        }
        
        Debug.Log($"Status: {message}");
    }
    
    // 简单旋转组件
    public class SimpleSpin : MonoBehaviour
    {
        public float speed = 15f;
        void Update() { transform.Rotate(0, speed * Time.deltaTime, 0); }
    }
}

// 数据模型类保持不变
[System.Serializable]
public class GenerationRequest
{
    public string prompt;
    public int steps = 64;
    public float guidance_scale = 15.0f;
    public bool simplify = true;
}

[System.Serializable]
public class GenerationResponse
{
    public string model_id;
    public string filename;
    public string download_url;
    public int vertices;
    public int faces;
    public float file_size_kb;
    public float generation_time;
}