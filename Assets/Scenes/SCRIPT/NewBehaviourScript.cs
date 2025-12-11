using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System; // 添加这个！
using System.IO;

public class NewBehaviourScript : MonoBehaviour
{
    
    [Header("文件设置")]
    public string modelPath; // 在Inspector中设置
    
    [Header("显示设置")]
    public Vector3 spawnPosition = new Vector3(0, 1, 2);
    public float scale = 1.0f;
    
    private GameObject loadedModel;
    
    void Start()
    {
        Debug.Log("📦 ModelLoad 启动");
        
        // 如果没有设置路径，尝试查找最新文件
        if (string.IsNullOrEmpty(modelPath))
        {
            FindAndLoadLatestModel();
        }
        else
        {
            LoadModel(modelPath);
        }
    }
    
    void FindAndLoadLatestModel()
    {
        string searchPath = @"C:\Users\19980\shap-e\generated_models\";
        
        if (!Directory.Exists(searchPath))
        {
            Debug.LogError($"目录不存在: {searchPath}");
            return;
        }
        
        string[] glbFiles = Directory.GetFiles(searchPath, "*.glb");
        
        if (glbFiles.Length == 0)
        {
            Debug.LogWarning("没有找到GLB文件");
            return;
        }
        
        // 按修改时间排序，取最新的
        string latestFile = glbFiles[0];
        DateTime latestTime = File.GetLastWriteTime(latestFile);
        
        for (int i = 1; i < glbFiles.Length; i++)
        {
            DateTime currentTime = File.GetLastWriteTime(glbFiles[i]);
            if (currentTime > latestTime)
            {
                latestFile = glbFiles[i];
                latestTime = currentTime;
            }
        }
        
        Debug.Log($"找到最新文件: {latestFile}");
        LoadModel(latestFile);
    }
    
    public void LoadModel(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"文件不存在: {filePath}");
            return;
        }
        
        Debug.Log($"正在加载: {filePath}");
        
        // 清理旧模型
        if (loadedModel != null)
            Destroy(loadedModel);
        
        // 创建占位模型
        CreatePlaceholderModel(filePath);
    }
    
    void CreatePlaceholderModel(string originalPath)
    {
        // 创建占位物体
        loadedModel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        loadedModel.name = "Placeholder_Model";
        loadedModel.transform.position = spawnPosition;
        loadedModel.transform.localScale = Vector3.one * scale;
        
        // 设置颜色
        FileInfo info = new FileInfo(originalPath);
        float sizeMB = info.Length / (1024f * 1024f);
        
        if (sizeMB > 0.5f)
        {
            loadedModel.GetComponent<Renderer>().material.color = Color.green;
            Debug.Log($"✅ 大文件({sizeMB:F2}MB)，可能是有效模型");
        }
        else
        {
            loadedModel.GetComponent<Renderer>().material.color = Color.red;
            Debug.Log($"⚠️ 小文件({sizeMB:F2}MB)，可能不是有效模型");
        }
        
        // 添加旋转
        loadedModel.AddComponent<ObjectRotator>().speed = 40f;
        
        Debug.Log($"占位模型创建完成: {Path.GetFileName(originalPath)}");
    }
}

// 重命名旋转脚本，避免与SimpleRotator冲突
public class ObjectRotator : MonoBehaviour
{
    public float speed = 30f;
    
    void Update()
    {
        transform.Rotate(Vector3.up * speed * Time.deltaTime);
    }
}
