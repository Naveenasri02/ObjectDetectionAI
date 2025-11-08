using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ObjectDetection
{
    /// <summary>
    /// Editor script to automatically set up the Object Detection scene
    /// Attach this to any GameObject and press Play, or call SetupScene() from the Inspector
    /// </summary>
    public class SceneSetup : MonoBehaviour
    {
        [ContextMenu("Setup Scene")]
        public void SetupScene()
        {
            Debug.Log("SceneSetup: Starting scene setup...");

            // Create Canvas
            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObj.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            // Create Webcam Display (RawImage)
            GameObject webcamDisplayObj = new GameObject("WebcamDisplay");
            webcamDisplayObj.transform.SetParent(canvasObj.transform, false);
            RawImage webcamDisplay = webcamDisplayObj.AddComponent<RawImage>();
            RectTransform webcamRect = webcamDisplayObj.GetComponent<RectTransform>();
            webcamRect.anchorMin = new Vector2(0.1f, 0.2f);
            webcamRect.anchorMax = new Vector2(0.9f, 0.9f);
            webcamRect.offsetMin = Vector2.zero;
            webcamRect.offsetMax = Vector2.zero;
            AspectRatioFitter aspectFitter = webcamDisplayObj.AddComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            // Create Status Text (Top)
            GameObject statusTextObj = new GameObject("StatusText");
            statusTextObj.transform.SetParent(canvasObj.transform, false);
            TextMeshProUGUI statusText = statusTextObj.AddComponent<TextMeshProUGUI>();
            statusText.text = "Initializing...";
            statusText.fontSize = 24;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.white;
            RectTransform statusRect = statusTextObj.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0, 0.92f);
            statusRect.anchorMax = new Vector2(1, 0.98f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;

            // Create Result Panel
            GameObject resultPanelObj = new GameObject("ResultPanel");
            resultPanelObj.transform.SetParent(canvasObj.transform, false);
            Image resultPanelImage = resultPanelObj.AddComponent<Image>();
            resultPanelImage.color = new Color(0, 0, 0, 0.8f);
            RectTransform resultRect = resultPanelObj.GetComponent<RectTransform>();
            resultRect.anchorMin = new Vector2(0.1f, 0.05f);
            resultRect.anchorMax = new Vector2(0.9f, 0.15f);
            resultRect.offsetMin = Vector2.zero;
            resultRect.offsetMax = Vector2.zero;
            resultPanelObj.SetActive(false);

            // Create Detection Result Text (inside Result Panel)
            GameObject detectionTextObj = new GameObject("DetectionResultText");
            detectionTextObj.transform.SetParent(resultPanelObj.transform, false);
            TextMeshProUGUI detectionText = detectionTextObj.AddComponent<TextMeshProUGUI>();
            detectionText.text = "";
            detectionText.fontSize = 20;
            detectionText.alignment = TextAlignmentOptions.TopLeft;
            detectionText.color = Color.green;
            RectTransform detectionRect = detectionTextObj.GetComponent<RectTransform>();
            detectionRect.anchorMin = Vector2.zero;
            detectionRect.anchorMax = Vector2.one;
            detectionRect.offsetMin = new Vector2(10, 10);
            detectionRect.offsetMax = new Vector2(-10, -10);

            // Create Error Panel
            GameObject errorPanelObj = new GameObject("ErrorPanel");
            errorPanelObj.transform.SetParent(canvasObj.transform, false);
            Image errorPanelImage = errorPanelObj.AddComponent<Image>();
            errorPanelImage.color = new Color(1, 0, 0, 0.7f);
            RectTransform errorRect = errorPanelObj.GetComponent<RectTransform>();
            errorRect.anchorMin = new Vector2(0.25f, 0.45f);
            errorRect.anchorMax = new Vector2(0.75f, 0.55f);
            errorRect.offsetMin = Vector2.zero;
            errorRect.offsetMax = Vector2.zero;
            errorPanelObj.SetActive(false);

            // Create Error Text (inside Error Panel)
            GameObject errorTextObj = new GameObject("ErrorText");
            errorTextObj.transform.SetParent(errorPanelObj.transform, false);
            TextMeshProUGUI errorText = errorTextObj.AddComponent<TextMeshProUGUI>();
            errorText.text = "";
            errorText.fontSize = 18;
            errorText.alignment = TextAlignmentOptions.Center;
            errorText.color = Color.white;
            RectTransform errorTextRect = errorTextObj.GetComponent<RectTransform>();
            errorTextRect.anchorMin = Vector2.zero;
            errorTextRect.anchorMax = Vector2.one;
            errorTextRect.offsetMin = new Vector2(10, 10);
            errorTextRect.offsetMax = new Vector2(-10, -10);

            // Create Object Detection Controller
            GameObject controllerObj = new GameObject("ObjectDetectionController");

            // Add the three main scripts
            OpenRouterAPI apiClient = controllerObj.AddComponent<OpenRouterAPI>();
            DetectionUIManager uiManager = controllerObj.AddComponent<DetectionUIManager>();
            WebcamObjectDetection webcamDetection = controllerObj.AddComponent<WebcamObjectDetection>();

            // Wire up references using reflection (since fields are private SerializeField)
            // For WebcamObjectDetection
            var webcamType = typeof(WebcamObjectDetection);
            webcamType.GetField("webcamDisplay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(webcamDetection, webcamDisplay);
            webcamType.GetField("apiClient", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(webcamDetection, apiClient);
            webcamType.GetField("uiManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(webcamDetection, uiManager);

            // For DetectionUIManager
            var uiType = typeof(DetectionUIManager);
            uiType.GetField("detectionResultText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(uiManager, detectionText);
            uiType.GetField("statusText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(uiManager, statusText);
            uiType.GetField("errorText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(uiManager, errorText);
            uiType.GetField("resultPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(uiManager, resultPanelObj);
            uiType.GetField("errorPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(uiManager, errorPanelObj);

            Debug.Log("SceneSetup: Scene setup complete!");
            Debug.Log("SceneSetup: You can now delete this SceneSetup component and save the scene.");
            Debug.Log("SceneSetup: Press 'S' in Play Mode to capture and detect objects!");

            #if UNITY_EDITOR
            EditorUtility.DisplayDialog("Scene Setup Complete",
                "The Object Detection scene has been set up successfully!\n\n" +
                "You can now:\n" +
                "1. Delete this SceneSetup component\n" +
                "2. Save the scene (Ctrl+S)\n" +
                "3. Press Play and press 'S' to test", "OK");
            #endif
        }
    }
}
