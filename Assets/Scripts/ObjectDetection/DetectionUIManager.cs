using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ObjectDetection
{
    /// <summary>
    /// Manages the UI display for object detection results and status messages
    /// </summary>
    public class DetectionUIManager : MonoBehaviour
    {
        [Header("UI Text Elements")]
        [SerializeField] private TextMeshProUGUI detectionResultText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI errorText;

        [Header("UI Panels")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private GameObject errorPanel;

        [Header("Display Settings")]
        [SerializeField] private Color successColor = Color.green;
        [SerializeField] private Color errorColor = Color.red;
        [SerializeField] private Color statusColor = Color.white;
        [SerializeField] private float errorDisplayDuration = 5f;

        private float errorDisplayTimer = 0f;

        private void Start()
        {
            // Initialize UI
            ClearAllDisplays();
        }

        private void Update()
        {
            // Auto-hide error messages after duration
            if (errorPanel != null && errorPanel.activeSelf && errorDisplayTimer > 0)
            {
                errorDisplayTimer -= Time.deltaTime;
                if (errorDisplayTimer <= 0)
                {
                    HideError();
                }
            }
        }

        /// <summary>
        /// Display the detected objects result
        /// </summary>
        public void DisplayDetectionResult(string detectedObjects)
        {
            if (detectionResultText != null)
            {
                detectionResultText.text = $"<b>Detected Objects:</b>\n\n{detectedObjects}";
                detectionResultText.color = successColor;
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(true);
            }

            HideError();
        }

        /// <summary>
        /// Display a status message
        /// </summary>
        public void DisplayStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = statusColor;
            }
        }

        /// <summary>
        /// Display an error message
        /// </summary>
        public void DisplayError(string errorMessage)
        {
            if (errorText != null)
            {
                errorText.text = $"<b>Error:</b> {errorMessage}";
                errorText.color = errorColor;
            }

            if (errorPanel != null)
            {
                errorPanel.SetActive(true);
            }

            errorDisplayTimer = errorDisplayDuration;
        }

        /// <summary>
        /// Clear the detection result display
        /// </summary>
        public void ClearDetectionResult()
        {
            if (detectionResultText != null)
            {
                detectionResultText.text = "";
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Hide the error display
        /// </summary>
        public void HideError()
        {
            if (errorPanel != null)
            {
                errorPanel.SetActive(false);
            }

            errorDisplayTimer = 0f;
        }

        /// <summary>
        /// Clear all UI displays
        /// </summary>
        public void ClearAllDisplays()
        {
            ClearDetectionResult();
            HideError();

            if (statusText != null)
            {
                statusText.text = "Initializing...";
            }
        }

        /// <summary>
        /// Set the visibility of the result panel
        /// </summary>
        public void SetResultPanelVisible(bool visible)
        {
            if (resultPanel != null)
            {
                resultPanel.SetActive(visible);
            }
        }
    }
}
