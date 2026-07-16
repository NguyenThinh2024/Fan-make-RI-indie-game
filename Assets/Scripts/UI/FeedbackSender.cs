using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using UnityEngine.UI;
using TMPro;

public class FeedbackSender : MonoBehaviour
{
    public string webhookURL = "https://nguyenthinh2021.app.n8n.cloud/webhook-test/a1d21066-fd06-4f4d-9bd6-1daafcb386e6";
    public TMP_InputField tMP_InputField;

    public void SendFeedback()
    {
        string message = tMP_InputField.text;

        if (string.IsNullOrEmpty(message))
        {
            Debug.Log("Empty message!");
            return;
        }

        StartCoroutine(PostFeedback(message));
    }

    IEnumerator PostFeedback(string message)
    {
        WWWForm form = new WWWForm();
        form.AddField("playerId", SystemInfo.deviceUniqueIdentifier);
        form.AddField("message", message);
        form.AddField("time", System.DateTime.Now.ToString());

        UnityWebRequest www = UnityWebRequest.Post(webhookURL, form);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
            Debug.Log("Sent! " + www.downloadHandler.text);
        else
            Debug.Log("Error: " + www.error);
            Debug.Log(webhookURL);
    }
}