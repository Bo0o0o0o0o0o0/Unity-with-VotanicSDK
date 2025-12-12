using UnityEngine;
using GLTFast;
using System.IO;
using System.Collections;
using System.Threading.Tasks;
using System.Collections.Generic;


public class AutoGLBLoader : MonoBehaviour
{
    [Header("文件夹设置")]
    public string watchFolder = @"C:\Users\19980\shap-e\generated_models\";
    public float checkInterval = 2.0f; // 检查间隔（秒）
    
    [Header("加载设置")]
    public Vector3 spawnPosition = new Vector3(0, 1, 3);
    public float modelScale = 1.0f;
    public int maxModels = 5; // 最大显示模型数量
    
    [Header("布局设置")]
    public float spacingX = 3f;
    public float spacingZ = 3f;
    public int gridWidth = 3;
    
    private List<string> loadedModels = new List<string>();
    private Dictionary<string, GameObject> spawnedModels = new Dictionary<string, GameObject>();
    private FileSystemWatcher fileWatcher;
    private Queue<string> filesToLoad = new Queue<string>();
    
    void Start()
    {
        Debug.Log("🔍 启动GLB自动加载器");
        
        // 1. 初始化文件夹
        InitializeWatchFolder();
        
        // 2. 启动监控
        StartCoroutine(FileMonitorCoroutine());
        
        // 3. 启动加载处理器
        StartCoroutine(LoadQueueProcessor());
        
        // 4. 加载已存在的模型
        LoadExistingModels();
    }
    
    void InitializeWatchFolder()
    {
        if (!Directory.Exists(watchFolder))
        {
            Directory.CreateDirectory(watchFolder);
            Debug.Log($"📁 创建文件夹: {watchFolder}");
        }
        
        // 创建文件系统监视器
        fileWatcher = new FileSystemWatcher();
        fileWatcher.Path = watchFolder;
        fileWatcher.Filter = "*.glb";
        fileWatcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite;
        fileWatcher.EnableRaisingEvents = true;
        
        // 监听新文件事件
        fileWatcher.Created += OnFileCreated;
        fileWatcher.Changed += OnFileChanged;
        
        Debug.Log($"📁 监控文件夹: {watchFolder}");
    }
    
    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        Debug.Log($"📄 检测到新文件: {e.Name}");
        AddFileToQueue(e.FullPath);
    }
    
    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        // 避免重复触发
        if (!loadedModels.Contains(e.FullPath))
        {
            Debug.Log($"📄 文件更新: {e.Name}");
            AddFileToQueue(e.FullPath);
        }
    }
    
    void AddFileToQueue(string filePath)
    {
        lock (filesToLoad)
        {
            if (!filesToLoad.Contains(filePath))
            {
                filesToLoad.Enqueue(filePath);
                Debug.Log($"📥 添加到加载队列: {Path.GetFileName(filePath)}");
            }
        }
    }
    
    IEnumerator FileMonitorCoroutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(checkInterval);
            
            // 也可以定期扫描文件夹
            string[] newFiles = Directory.GetFiles(watchFolder, "*.glb");
            
            foreach (string file in newFiles)
            {
                if (!loadedModels.Contains(file))
                {
                    AddFileToQueue(file);
                }
            }
        }
    }
    
    IEnumerator LoadQueueProcessor()
    {
        while (true)
        {
            if (filesToLoad.Count > 0)
            {
                string fileToLoad;
                lock (filesToLoad)
                {
                    fileToLoad = filesToLoad.Dequeue();
                }
                
                // 等待文件完全写入
                yield return StartCoroutine(WaitForFileReady(fileToLoad));
                
                // 加载模型
                yield return StartCoroutine(LoadSingleModel(fileToLoad));
            }
            
            yield return null;
        }
    }
    
    IEnumerator WaitForFileReady(string filePath)
{
    float timeout = 10f;
    float startTime = Time.time;
    bool fileReady = false;
    
    while (Time.time - startTime < timeout && !fileReady)
    {
        fileReady = false; // 重置状态
        
        try
        {
            using (FileStream fs = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                // 文件可以打开，说明写入完成
                fileReady = true;
            }
        }
        catch
        {
            // 文件还在写入中，继续等待
            fileReady = false;
        }
        
        if (fileReady)
        {
            Debug.Log($"✅ 文件就绪: {Path.GetFileName(filePath)}");
            yield break;
        }
        else
        {
            Debug.Log($"⏳ 等待文件就绪: {Path.GetFileName(filePath)}");
            yield return new WaitForSeconds(0.5f);
        }
    }
    
    Debug.LogError($"❌ 文件等待超时: {Path.GetFileName(filePath)}");
}
    
    IEnumerator LoadSingleModel(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"❌ 文件不存在: {filePath}");
            yield break;
        }
        
        if (loadedModels.Contains(filePath))
        {
            Debug.Log($"⚠️ 文件已加载过: {Path.GetFileName(filePath)}");
            yield break;
        }
        
        Debug.Log($"🔄 开始加载: {Path.GetFileName(filePath)}");
        
        // 创建模型容器
        string modelName = $"Model_{Path.GetFileNameWithoutExtension(filePath)}_{Time.frameCount}";
        GameObject container = new GameObject(modelName);
        
        // 计算布局位置
        int modelIndex = loadedModels.Count;
        Vector3 position = CalculateGridPosition(modelIndex);
        container.transform.position = position;
        
        // 标记为正在加载
        container.AddComponent<LoadingIndicator>();
        
        // 异步加载
        yield return StartCoroutine(LoadGLBAsync(filePath, container));
        
        if (container != null)
        {
            // 添加交互组件
            AddInteractionComponents(container, filePath);
            
            // 添加到管理列表
            loadedModels.Add(filePath);
            spawnedModels[filePath] = container;
            
            Debug.Log($"🎉 加载完成: {Path.GetFileName(filePath)}");
            
            // 清理旧模型（如果超过最大数量）
            CleanupOldModels();
        }
    }
    
    IEnumerator LoadGLBAsync(string filePath, GameObject container)
    {
        var gltf = new GltfImport();
        
        // 使用Task转换为Coroutine
        Task<bool> loadTask = gltf.Load(filePath);
        
        while (!loadTask.IsCompleted)
        {
            yield return null;
        }
        
        if (!loadTask.Result)
        {
            Debug.LogError($"❌ 加载失败: {Path.GetFileName(filePath)}");
            Destroy(container);
            yield break;
        }
        
        Task<bool> instantiateTask = gltf.InstantiateMainSceneAsync(container.transform);
        
        while (!instantiateTask.IsCompleted)
        {
            yield return null;
        }
        
        if (!instantiateTask.Result)
        {
            Debug.LogError($"❌ 实例化失败: {Path.GetFileName(filePath)}");
            Destroy(container);
            yield break;
        }
        
        // 设置缩放
        container.transform.localScale = Vector3.one * modelScale;
        
        // 移除加载指示器
        var indicator = container.GetComponent<LoadingIndicator>();
        if (indicator != null) Destroy(indicator);
    }
    
    Vector3 CalculateGridPosition(int index)
    {
        int row = index / gridWidth;
        int col = index % gridWidth;
        
        return new Vector3(
            spawnPosition.x + col * spacingX,
            spawnPosition.y,
            spawnPosition.z + row * spacingZ
        );
    }
    
    void AddInteractionComponents(GameObject obj, string filePath)
    {
        // 添加旋转
        var spinner = obj.AddComponent<SimpleSpin>();
        spinner.speed = 15f;
        
        // 添加点击交互
        var collider = obj.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        
        // 添加标签显示
        CreateModelLabel(obj, Path.GetFileNameWithoutExtension(filePath));
    }
    
    void CreateModelLabel(GameObject model, string name)
    {
        // 这里可以创建3D Text或UI标签
        // 简化版：记录日志
        Debug.Log($"🏷️ 模型标签: {name}");
    }
    
    void CleanupOldModels()
    {
        if (loadedModels.Count > maxModels)
        {
            int removeCount = loadedModels.Count - maxModels;
            for (int i = 0; i < removeCount; i++)
            {
                string oldFile = loadedModels[0];
                if (spawnedModels.ContainsKey(oldFile))
                {
                    Destroy(spawnedModels[oldFile]);
                    spawnedModels.Remove(oldFile);
                }
                loadedModels.RemoveAt(0);
                Debug.Log($"🗑️ 清理旧模型: {Path.GetFileName(oldFile)}");
            }
        }
    }
    
    void LoadExistingModels()
    {
        string[] existingFiles = Directory.GetFiles(watchFolder, "*.glb");
        
        Debug.Log($"📁 发现 {existingFiles.Length} 个现有GLB文件");
        
        foreach (string file in existingFiles)
        {
            AddFileToQueue(file);
        }
    }
    
    void OnDestroy()
    {
        if (fileWatcher != null)
        {
            fileWatcher.Dispose();
        }
    }
}

// 加载指示器
public class LoadingIndicator : MonoBehaviour
{
    void Update()
    {
        transform.Rotate(0, 90 * Time.deltaTime, 0);
    }
    
    void OnDestroy()
    {
        // 可以在这里添加加载完成的效果
    }
}

// 简单旋转
public class SimpleSpin : MonoBehaviour
{
    public float speed = 15f;
    
    void Update()
    {
        transform.Rotate(0, speed * Time.deltaTime, 0);
    }
}