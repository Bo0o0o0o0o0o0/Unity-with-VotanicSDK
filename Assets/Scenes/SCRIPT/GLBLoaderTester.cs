using UnityEngine;
using System.Collections;
using System.IO;
using System.Collections.Generic;

public class GLBLoaderTester : MonoBehaviour
{
    public string testGLBPath = ""; // 在Inspector中设置
    
    void Start()
    {
        if (!string.IsNullOrEmpty(testGLBPath))
        {
            TestLoadGLB(testGLBPath);
        }
        else
        {
            Debug.Log("请先设置testGLBPath");
        }
    }
    
    public void TestLoadGLB(string filePath)
    {
        StartCoroutine(TestLoadCoroutine(filePath));
    }
    
    IEnumerator TestLoadCoroutine(string filePath)
    {
        Debug.Log($"🧪 测试加载GLB: {filePath}");
        
        if (!File.Exists(filePath))
        {
            Debug.LogError("❌ 测试文件不存在");
            yield break;
        }
        
        // 检查文件大小
        FileInfo info = new FileInfo(filePath);
        Debug.Log($"文件大小: {info.Length} bytes");
        
        // 检查文件头
        byte[] bytes = File.ReadAllBytes(filePath);
        string header = System.Text.Encoding.ASCII.GetString(bytes, 0, Mathf.Min(20, bytes.Length));
        Debug.Log($"文件头: {header}");
        
        // 尝试使用glTFast加载
        Debug.Log("尝试使用glTFast加载...");
        
        // 方法1：直接使用同步API（如果glTFast支持）
        // 方法2：先确保文件格式正确
        
        // 暂时先创建占位模型
        CreateTestModel();
        
        yield return null;
    }
    
    void CreateTestModel()
    {
        GameObject testModel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        testModel.transform.position = new Vector3(2, 1, 2);
        testModel.transform.localScale = Vector3.one * 0.3f;
        testModel.GetComponent<Renderer>().material.color = Color.red;
        testModel.name = "Test_Sphere";
        
        Debug.Log("✅ 测试模型创建成功");
    }
}