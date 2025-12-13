using UnityEngine;

public class Modelload : MonoBehaviour
{
    void Start()
    {
        Debug.Log("✅ SimpleTest脚本已启动！");
        
        // 创建简单的立方体
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "TestCube";
        cube.transform.position = new Vector3(0, 1, 0);
        cube.transform.localScale = Vector3.one * 2f;
        
        // 设置颜色
        cube.GetComponent<Renderer>().material.color = Color.blue;
        
        Debug.Log("🎯 测试立方体创建成功！");
    }
    
    void Update()
    {
        // 让立方体旋转
        GameObject cube = GameObject.Find("TestCube");
        if (cube != null)
        {
            cube.transform.Rotate(Vector3.up * 30 * Time.deltaTime);
        }
    }
}