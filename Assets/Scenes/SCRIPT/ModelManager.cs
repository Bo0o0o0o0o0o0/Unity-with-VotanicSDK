using UnityEngine;
using GLTFast;
using System.Threading.Tasks;
using System.Collections;
using System.IO;

public class SimpleModelManager : MonoBehaviour
{
    public Vector3 spawnPosition = new Vector3(0, 1, 2);
    private GameObject currentModel;
    private GltfImport gltf;
    
    public void LoadModel(string filePath)
    {
        StartCoroutine(LoadModelCoroutine(filePath));
    }
    
    IEnumerator LoadModelCoroutine(string filePath)
    {
        Debug.Log($"📂 加载模型: {filePath}");
        
        // 1. 检查文件
        if (!File.Exists(filePath))
        {
            Debug.LogError("❌ 文件不存在");
            yield break;
        }
        
        FileInfo info = new FileInfo(filePath);
        Debug.Log($"文件大小: {info.Length} bytes");
        
        // 2. 清理旧模型
        ClearCurrentModel();
        
        // 3. 尝试glTFast加载
        Debug.Log("尝试glTFast加载...");
        
        // 创建GltfImport实例
        gltf = new GltfImport();
        
        // 创建加载任务
        Task<bool> loadTask = LoadGLBAsync(filePath);
        
        // 等待加载完成
        float startTime = Time.time;
        while (!loadTask.IsCompleted && Time.time - startTime < 10f) // 10秒超时
        {
            Debug.Log($"等待加载... {Time.time - startTime:F1}s");
            yield return null;
        }
        
        if (!loadTask.IsCompleted)
        {
            Debug.LogError("❌ 加载超时");
            yield break;
        }
        
        bool success = loadTask.Result;
        
        if (!success)
        {
            Debug.LogError("❌ GLB加载失败，使用占位模型");
            CreatePlaceholderModel();
            yield break;
        }
        
        // 4. 实例化模型
        Debug.Log("实例化模型...");
        currentModel = new GameObject("Loaded_GLB_Model");
        currentModel.transform.position = spawnPosition;
        
        bool instantiated = gltf.InstantiateMainScene(currentModel.transform);
        
        if (instantiated)
        {
            Debug.Log("✅ GLB模型加载成功！");
            currentModel.transform.localScale = Vector3.one * 0.5f;
            currentModel.AddComponent<SimpleRotator>();
        
            // 统计信息
            CountModelInfo();
        }
        else
        {
            Debug.LogError("❌ 实例化失败，使用占位模型");
            CreatePlaceholderModel();
        }
    }
    
    async Task<bool> LoadGLBAsync(string filePath)
    {
        try
        {
            Debug.Log("开始异步加载...");
            var settings = new ImportSettings();
            bool success = await gltf.Load(filePath, settings);
            return success;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"加载异常: {e.Message}");
            return false;
        }
    }
    
    void CreatePlaceholderModel()
    {
        currentModel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        currentModel.name = "Placeholder_Cube";
        currentModel.transform.position = spawnPosition;
        currentModel.transform.localScale = Vector3.one * 0.5f;
        currentModel.GetComponent<Renderer>().material.color = Color.green;
        currentModel.AddComponent<SimpleRotator>();
        
        Debug.Log("使用占位立方体");
    }
    
    void CountModelInfo()
    {
        if (currentModel == null) return;
        
        var meshFilters = currentModel.GetComponentsInChildren<MeshFilter>();
        int vertexCount = 0;
        int triangleCount = 0;
        
        foreach (var mf in meshFilters)
        {
            if (mf.sharedMesh != null)
            {
                vertexCount += mf.sharedMesh.vertexCount;
                triangleCount += mf.sharedMesh.triangles.Length / 3;
            }
        }
        
        Debug.Log($"模型信息: {vertexCount}顶点, {triangleCount}面");
    }
    
    void ClearCurrentModel()
    {
        if (currentModel != null)
            Destroy(currentModel);
        
        if (gltf != null)
        {
            gltf.Dispose();
            gltf = null;
        }
    }
}

public class SimpleRotator : MonoBehaviour
{
    public float speed = 30f;
    
    void Update()
    {
        transform.Rotate(Vector3.up * speed * Time.deltaTime);
    }
}