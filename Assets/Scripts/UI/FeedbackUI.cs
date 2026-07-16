using UnityEngine;

public class FeedbackUI : MonoBehaviour
{
    public GameObject feedbackPanel;

    public void OpenFeedback()
    {
        feedbackPanel.SetActive(true);
    }

    public void CloseFeedback()
    {
        feedbackPanel.SetActive(false);
    }
}