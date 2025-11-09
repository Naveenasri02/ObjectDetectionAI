using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace ObjectDetection
{
    /// <summary>
    /// Main controller for webcam-based object detection
    /// Captures webcam feed and triggers object detection when 'S' key is pressed
    /// </summary>
    public class WebcamObjectDetection : MonoBehaviour
    {
        [Header("Webcam Settings")]
        [SerializeField] private int requestedWidth = 1280;
        [SerializeField] private int requestedHeight = 720;
        [SerializeField] private int requestedFPS = 30;
        [SerializeField] private RawImage webcamDisplay;

        [Header("Detection Settings")]
        [SerializeField] private KeyCode captureKey = KeyCode.S;

        [Header("Predefined Item List")]
        [SerializeField] private string[] predefinedItems = new string[]
        {
            "motorcycle",
            "bicycle",
            "helicopter",
            "drum",
            "doll",
            "bubble gun",
            "car"
        };

        [Header("References")]
        [SerializeField] private OpenRouterAPI apiClient;
        [SerializeField] private DetectionUIManager uiManager;

        private WebCamTexture webcamTexture;
        private bool isProcessing = false;

        private void Start()
        {
            InitializeWebcam();
        }

        private void InitializeWebcam()
        {
            if (WebCamTexture.devices.Length == 0)
            {
                Debug.LogError("WebcamObjectDetection: No webcam devices found!");
                if (uiManager != null)
                    uiManager.DisplayError("No webcam found!");
                return;
            }

            // Get the first available webcam
            WebCamDevice device = WebCamTexture.devices[0];
            Debug.Log($"WebcamObjectDetection: Using webcam: {device.name}");

            // Create and configure webcam texture
            webcamTexture = new WebCamTexture(device.name, requestedWidth, requestedHeight, requestedFPS);

            // Display webcam feed on RawImage if assigned
            if (webcamDisplay != null)
            {
                webcamDisplay.texture = webcamTexture;
                webcamDisplay.material.mainTexture = webcamTexture;
            }

            // Start the webcam
            webcamTexture.Play();
            Debug.Log("WebcamObjectDetection: Webcam started successfully");

            if (uiManager != null)
                uiManager.DisplayStatus("Webcam ready. Press 'S' to detect objects.");
        }

        private void Update()
        {
            // Check for capture key press (using new Input System)
            if (Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame && !isProcessing)
            {
                CaptureAndDetect();
            }

            // Update webcam display aspect ratio
            if (webcamDisplay != null && webcamTexture != null && webcamTexture.width > 100)
            {
                float ratio = (float)webcamTexture.width / (float)webcamTexture.height;
                AspectRatioFitter fitter = webcamDisplay.GetComponent<AspectRatioFitter>();
                if (fitter != null)
                {
                    fitter.aspectRatio = ratio;
                }
            }
        }

        private void CaptureAndDetect()
        {
            if (webcamTexture == null || !webcamTexture.isPlaying)
            {
                Debug.LogWarning("WebcamObjectDetection: Webcam is not ready!");
                if (uiManager != null)
                    uiManager.DisplayError("Webcam not ready!");
                return;
            }

            if (apiClient == null)
            {
                Debug.LogError("WebcamObjectDetection: API client not assigned!");
                if (uiManager != null)
                    uiManager.DisplayError("API client not configured!");
                return;
            }

            isProcessing = true;

            if (uiManager != null)
                uiManager.DisplayStatus("Capturing image...");

            // Capture the current frame
            Texture2D capturedFrame = CaptureFrame();

            if (capturedFrame != null)
            {
                Debug.Log("WebcamObjectDetection: Frame captured, sending to API...");

                if (uiManager != null)
                    uiManager.DisplayStatus("Analyzing image...");

                // Send to API for detection
                apiClient.DetectObjects(
                    capturedFrame,
                    OnDetectionSuccess,
                    OnDetectionError
                );
            }
            else
            {
                Debug.LogError("WebcamObjectDetection: Failed to capture frame!");
                if (uiManager != null)
                    uiManager.DisplayError("Failed to capture frame!");
                isProcessing = false;
            }
        }

        private Texture2D CaptureFrame()
        {
            try
            {
                // Create a new Texture2D with the same dimensions as the webcam
                Texture2D snapshot = new Texture2D(webcamTexture.width, webcamTexture.height, TextureFormat.RGB24, false);

                // Copy pixels from webcam texture
                snapshot.SetPixels(webcamTexture.GetPixels());
                snapshot.Apply();

                return snapshot;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"WebcamObjectDetection: Error capturing frame: {ex.Message}");
                return null;
            }
        }

        private void OnDetectionSuccess(string detectedObjects)
        {
            Debug.Log($"WebcamObjectDetection: Detection successful! Objects: {detectedObjects}");

            // Check which predefined items were found
            string matchedItems = CheckPredefinedItems(detectedObjects);

            if (uiManager != null)
            {
                // Display both matched items and original detection
                string displayResult = matchedItems + "\n\n--- All Detected Objects ---\n" + detectedObjects;
                uiManager.DisplayDetectionResult(displayResult);
                uiManager.DisplayStatus("Detection complete. Press 'S' to detect again.");
            }

            isProcessing = false;
        }

        /// <summary>
        /// Checks which predefined items match the detected objects
        /// </summary>
        private string CheckPredefinedItems(string detectedObjects)
        {
            if (string.IsNullOrEmpty(detectedObjects))
            {
                return "✗ No predefined items found";
            }

            // Convert to lowercase for case-insensitive matching
            string detectedLower = detectedObjects.ToLower();

            System.Collections.Generic.List<string> matchedItems = new System.Collections.Generic.List<string>();
            System.Collections.Generic.List<string> notFoundItems = new System.Collections.Generic.List<string>();

            // Check each predefined item
            foreach (string item in predefinedItems)
            {
                if (detectedLower.Contains(item.ToLower()))
                {
                    matchedItems.Add(item);
                }
                else
                {
                    notFoundItems.Add(item);
                }
            }

            // Build result string
            System.Text.StringBuilder result = new System.Text.StringBuilder();
            result.AppendLine("=== PREDEFINED ITEMS CHECK ===\n");

            if (matchedItems.Count > 0)
            {
                result.AppendLine("✓ FOUND:");
                foreach (string item in matchedItems)
                {
                    result.AppendLine($"  • {item}");
                }
            }
            else
            {
                result.AppendLine("✓ FOUND: None");
            }

            result.AppendLine();
            result.AppendLine("✗ NOT FOUND:");
            foreach (string item in notFoundItems)
            {
                result.AppendLine($"  • {item}");
            }

            Debug.Log($"Matched items: {string.Join(", ", matchedItems.ToArray())}");

            return result.ToString();
        }

        private void OnDetectionError(string error)
        {
            Debug.LogError($"WebcamObjectDetection: Detection failed: {error}");

            if (uiManager != null)
            {
                uiManager.DisplayError($"Detection failed: {error}");
                uiManager.DisplayStatus("Error occurred. Press 'S' to try again.");
            }

            isProcessing = false;
        }

        private void OnDestroy()
        {
            // Clean up webcam
            if (webcamTexture != null && webcamTexture.isPlaying)
            {
                webcamTexture.Stop();
            }
        }

        private void OnApplicationQuit()
        {
            // Ensure webcam is stopped when application quits
            if (webcamTexture != null && webcamTexture.isPlaying)
            {
                webcamTexture.Stop();
            }
        }

        // Public method to manually trigger detection (can be called from UI buttons)
        public void TriggerDetection()
        {
            CaptureAndDetect();
        }

        // Public method to check if webcam is ready
        public bool IsWebcamReady()
        {
            return webcamTexture != null && webcamTexture.isPlaying;
        }

        // Public method to get current processing status
        public bool IsProcessing()
        {
            return isProcessing;
        }
    }
}
