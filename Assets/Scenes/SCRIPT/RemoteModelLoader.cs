using UnityEngine;
using GLTFast;
using System.Collections;
using System.Threading.Tasks;

public class RemoteModelLoader : MonoBehaviour
{
    [Header("Server Configuration")]
    public string serverBaseUrl = "http://10.68.162.163:8000";  // 您的服务器地址
    
    [Header("Model Settings")]
    public Vector3 spawnPosition = new Vector3(0, 1, 3);
    public float modelScale = 1.0f;
    
    private GltfImport gltfInstance;
    
    // 从URL加载模型（供其他脚本调用）
    public void LoadModelFromUrl(string modelUrl)
    {
        StartCoroutine(LoadModelCoroutine(modelUrl));
    }
    
    // 通过模型ID加载（先获取URL再加载）
    public void LoadModelById(string modelId)
    {
        StartCoroutine(LoadModelByIdCoroutine(modelId));
    }
    
    // 生成新模型
    public void GenerateNewModel(string prompt)
    {
        StartCoroutine(GenerateAndLoadCoroutine(prompt));
    }
    
    IEnumerator LoadModelCoroutine(string modelUrl)
    {
        Debug.Log($"🌐 开始从URL加载模型: {modelUrl}");
        
        // 创建新的GLTFast实例
        gltfInstance = new GltfImport();
        
        // 使用Task转换为Coroutine
        Task<bool> loadTask = gltfInstance.Load(modelUrl);
        
        // 等待加载完成
        while (!loadTask.IsCompleted)
        {
            yield return null;
        }
        
        if (!loadTask.Result)
        {
            Debug.LogError($"❌ 模型加载失败: {modelUrl}");
            yield break;
        }
        
        Debug.Log("✅ 模型下载成功，开始实例化...");
        
        // 创建容器
        GameObject container = new GameObject($"RemoteModel_{System.DateTime.Now:HHmmss}");
        container.transform.position = spawnPosition;
        
        // 实例化到场景
        Task<bool> instantiateTask = gltfInstance.InstantiateMainSceneAsync(container.transform);
        while (!instantiateTask.IsCompleted)
        {
            yield return null;
        }
        
        if (instantiateTask.Result)
        {
            Debug.Log("🎉 远程模型实例化成功！");
            container.transform.localScale = Vector3.one * modelScale;
            
            // 添加旋转以便查看
            var spinner = container.AddComponent<SimpleSpin>();
            spinner.speed = 15f;
            
            // 添加碰撞体以便交互
            container.AddComponent<BoxCollider>();
        }
        else
        {
            Debug.LogError("❌ 模型实例化失败");
            Destroy(container);
        }
    }
    
    IEnumerator LoadModelByIdCoroutine(string modelId)
    {
        // 第一步：从服务器获取模型信息
        string infoUrl = $"{serverBaseUrl}/models";
        Debug.Log($"🔍 查询模型列表: {infoUrl}");
        
        using (var webRequest = UnityEngine.Networking.UnityWebRequest.Get(infoUrl))
        {
            yield return webRequest.SendWebRequest();
            
            if (webRequest.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogError($"❌ 获取模型列表失败: {webRequest.error}");
                yield break;
            }
            
            // 解析JSON响应
            var modelList = JsonUtility.FromJson<ModelListResponse>(webRequest.downloadHandler.text);
            
            // 查找指定ID的模型
            string targetUrl = null;
            foreach (var model in modelList.models)
            {
                if (model.id == modelId)
                {
                    targetUrl = model.url;
                    break;
                }
            }
            
            if (string.IsNullOrEmpty(targetUrl))
            {
                Debug.LogError($"❌ 未找到ID为 {modelId} 的模型");
                yield break;
            }
            
            // 第二步：加载模型
            yield return StartCoroutine(LoadModelCoroutine(targetUrl));
        }
    }
    
    IEnumerator GenerateAndLoadCoroutine(string prompt)
    {
        Debug.Log($"🎨 开始生成模型: '{prompt}'");
        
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
        
        // 发送生成请求
        using (var webRequest = new UnityEngine.Networking.UnityWebRequest(generateUrl, "POST"))
        {
            byte[] jsonToSend = new System.Text.UTF8Encoding().GetBytes(jsonData);
            webRequest.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(jsonToSend);
            webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            
            // 设置较长超时（生成需要时间）
            webRequest.timeout = 180;
            
            yield return webRequest.SendWebRequest();
            
            if (webRequest.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogError($"❌ 生成请求失败: {webRequest.error}");
                if (!string.IsNullOrEmpty(webRequest.downloadHandler.text))
                {
                    Debug.LogError($"响应: {webRequest.downloadHandler.text}");
                }
                yield break;
            }
            
            // 解析响应
            var response = JsonUtility.FromJson<GenerationResponse>(webRequest.downloadHandler.text);
            Debug.Log($"✅ 生成成功！模型ID: {response.model_id}");
            Debug.Log($"下载URL: {response.download_url}");
            
            // 等待几秒让文件完全就绪（可选）
            yield return new WaitForSeconds(2f);
            
            // 加载刚生成的模型
            yield return StartCoroutine(LoadModelCoroutine(response.download_url));
        }
    }
}

// 数据模型类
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

[System.Serializable]
public class ModelListResponse
{
    public int count;
    public ModelInfo[] models;
}

[System.Serializable]
public class ModelInfo
{
    public string id;
    public string filename;
    public string prompt;
    public string url;
    public float size_kb;
    public float created;
}