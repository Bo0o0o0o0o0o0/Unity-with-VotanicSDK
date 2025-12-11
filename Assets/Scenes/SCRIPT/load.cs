using UnityEngine;
using GLTFast;
using System.Threading.Tasks;
using System.IO;

public class load : MonoBehaviour
{
    public string glbFilePath = @"C:\Users\19980\shap-e\generated_models\3591de50_bottle.glb";
    public Vector3 spawnPosition = new Vector3(0, 1, 3);
    public float modelScale = 2.0f;
    
    async void Start()
    {
        Debug.Log("🎯 开始加载GLB模型 (glTFast 5.0+)");
        
        if (!File.Exists(glbFilePath))
        {
            Debug.LogError($"❌ 文件不存在: {glbFilePath}");
            return;
        }
        
        Debug.Log($"📦 文件大小: {new FileInfo(glbFilePath).Length} bytes");
        
        // 创建参考物体
        CreateReferenceObjects();
        
        try
        {
            // 使用 glTFast 5.0+ 的推荐方式
            await LoadAndInstantiateGLB();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 加载失败: {e.Message}");
            CreateErrorMarker($"失败: {e.GetType().Name}", Color.red);
        }
    }
    
    async Task LoadAndInstantiateGLB()
    {
        // 1. 创建 GltfImport 实例 - glTFast 5.0+ 需要传递下载器
        // 对于本地文件，可以直接传递null或者使用默认下载器
        var gltf = new GltfImport();
        Debug.Log("✅ GltfImport实例创建成功");
        
        // 2. 加载GLB文件
        Debug.Log("🔄 开始加载GLB文件...");
        
        // 使用Task等待加载完成
        var loadSuccess = await gltf.Load(glbFilePath);
        
        if (!loadSuccess)
        {
            Debug.LogError("❌ GLB加载失败");
            CreateErrorMarker("加载失败", Color.yellow);
            return;
        }
        
        Debug.Log("✅ GLB文件加载成功");
        
        // 3. 实例化模型
        Debug.Log("🔄 开始实例化模型...");
        
        GameObject container = new GameObject("Loaded_GLB_Model");
        container.transform.position = spawnPosition;
        
        var instantiateSuccess = await gltf.InstantiateMainSceneAsync(container.transform);
        
        if (!instantiateSuccess)
        {
            Debug.LogError("❌ 实例化失败");
            Destroy(container);
            CreateErrorMarker("实例化失败", Color.magenta);
            return;
        }
        
        Debug.Log("🎉 模型实例化成功！");
        
        // 调整大小和旋转
        container.transform.localScale = Vector3.one * modelScale;
        
        // 添加旋转组件（需要单独定义）
        container.AddComponent<SimpleSpin>().speed = 15f;
        
        // 计算模型信息
        CalculateModelInfo(container);
    }
    
    void CreateReferenceObjects()
    {
        // 左：参考立方体
        GameObject leftCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftCube.name = "Ref_Left";
        leftCube.transform.position = new Vector3(-3, 1, 3);
        leftCube.transform.localScale = Vector3.one * 1.5f;
        leftCube.GetComponent<Renderer>().material.color = Color.green;
        leftCube.AddComponent<SimpleSpin>().speed = 30f;
        
        // 右：参考球体
        GameObject rightSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightSphere.name = "Ref_Right";
        rightSphere.transform.position = new Vector3(3, 1, 3);
        rightSphere.transform.localScale = Vector3.one * 1.5f;
        rightSphere.GetComponent<Renderer>().material.color = Color.yellow;
        rightSphere.AddComponent<SimpleSpin>().speed = -20f; // 反向旋转
        
        Debug.Log("✅ 参考物体创建完成");
    }
    
    void CalculateModelInfo(GameObject model)
    {
        int vertexCount = 0;
        int triangleCount = 0;
        int meshCount = 0;
        
        var meshFilters = model.GetComponentsInChildren<MeshFilter>();
        var skinnedMeshRenderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        
        meshCount = meshFilters.Length + skinnedMeshRenderers.Length;
        
        foreach (var mf in meshFilters)
        {
            if (mf.sharedMesh != null)
            {
                vertexCount += mf.sharedMesh.vertexCount;
                triangleCount += mf.sharedMesh.triangles.Length / 3;
            }
        }
        
        Debug.Log($"📊 模型统计:");
        Debug.Log($"  网格数量: {meshCount}");
        Debug.Log($"  顶点总数: {vertexCount}");
        Debug.Log($"  三角面总数: {triangleCount}");
        
        if (vertexCount == 0)
        {
            Debug.LogWarning("⚠️ 模型似乎没有几何数据");
        }
    }
    
    void CreateErrorMarker(string message, Color color)
    {
        GameObject errorObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        errorObj.name = $"Error_{message}";
        errorObj.transform.position = spawnPosition;
        errorObj.transform.localScale = new Vector3(0.5f, 1f, 0.5f);
        errorObj.GetComponent<Renderer>().material.color = color;
        
        Debug.Log($"⚠️ 错误标记: {message}");
    }
}

// 旋转组件（需要和主脚本在同一个文件或在其他文件中定义）
public class SimpleSpin : MonoBehaviour
{
    public float speed = 30f;
    
    void Update()
    {
        transform.Rotate(0, speed * Time.deltaTime, 0);
    }
}