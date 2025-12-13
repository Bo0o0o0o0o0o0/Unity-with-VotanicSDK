using UnityEngine;
using System.Collections;

public class NetworkDebug : MonoBehaviour
{
    void Start()
    {
        StartCoroutine(SimpleTest());
    }
    
    IEnumerator SimpleTest()
    {
        string url = "http://192.168.0.201:8000/health";
        Debug.Log($"测试: {url}");
        
        using (var request = UnityEngine.Networking.UnityWebRequest.Get(url))
        {
            request.timeout = 5;
            yield return request.SendWebRequest();
            
            Debug.Log($"Result = {request.result}");
            Debug.Log($"Error = '{request.error}'");
            Debug.Log($"Response Code = {request.responseCode}");
            
            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ 成功: {request.downloadHandler.text}");
            }
            else
            {
                Debug.LogError($"❌ 失败");
            }
        }
    }
}