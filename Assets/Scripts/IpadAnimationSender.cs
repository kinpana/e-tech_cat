using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class IpadAnimationSender : MonoBehaviour
{
    [Header("Server")]
    [SerializeField] private string serverUrl = "http://127.0.0.1:3000/api/set-animation";

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    public void SendAnimation(string animationName, string target = "all")
    {
        StartCoroutine(SendAnimationCoroutine(animationName, target));
    }

    private IEnumerator SendAnimationCoroutine(string animationName, string target)
    {
        string json =
            $"{{\"target\":\"{target}\",\"animation\":\"{animationName}\"}}";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using UnityWebRequest request = new UnityWebRequest(serverUrl, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        if (logDebug)
        {
            Debug.Log($"[IpadAnimationSender] POST {json}");
        }

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(
                $"[IpadAnimationSender] HTTP send failed: {request.responseCode} {request.error}"
            );
            yield break;
        }

        if (logDebug)
        {
            Debug.Log($"[IpadAnimationSender] HTTP sent: {request.downloadHandler.text}");
        }
    }
}