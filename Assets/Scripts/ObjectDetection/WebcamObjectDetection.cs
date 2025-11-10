using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace ObjectDetection
{
    /// <summary>
    /// Main controller for webcam-based object detection with automatic motion detection
    /// Continuously monitors webcam feed, detects when objects appear, and automatically captures when stable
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
        [SerializeField] private bool enableAutomaticDetection = true;

        [Header("Motion Detection Settings")]
        [SerializeField] private float motionThreshold = 0.05f; // Percentage of pixels that must change to detect object (vs baseline)
        [SerializeField] private float pixelChangeThreshold = 0.05f; // How much a pixel must change to count (0.0 to 1.0)
        [SerializeField] private float stabilityDuration = 1.5f; // Seconds object must be stable before capture
        [SerializeField] private float stabilityThreshold = 0.03f; // Frame-to-frame motion threshold for "stable" object
        [SerializeField] private float removalThreshold = 0.04f; // Scene must match baseline within this threshold for removal (increased for camera noise)
        [SerializeField] private float motionDropPercent = 0.7f; // Motion must drop this much from peak to detect removal (0.7 = 70% drop)
        [SerializeField] private int frameSkip = 1; // Process every N frames for performance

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

        [Header("Prefab Settings")]
        [SerializeField] private GameObject[] detectionPrefabs; // Assign prefabs in inspector
        [SerializeField] private Transform prefabParent; // Optional parent for spawned prefabs
        [SerializeField] private float spawnDistance = 1.0f; // Distance in front of camera to spawn
        [SerializeField] private Vector3 spawnOffset = Vector3.zero; // Additional spawn offset

        [Header("References")]
        [SerializeField] private OpenRouterAPI apiClient;
        [SerializeField] private DetectionUIManager uiManager;

        // System state
        private enum DetectionState
        {
            Initiated,
            Monitoring,
            ObjectDetected,
            WaitingForStability,
            Captured,
            Analysing,
            ObjectIdentified,
            ObjectRemoved
        }

        private DetectionState currentState = DetectionState.Initiated;
        private WebCamTexture webcamTexture;
        private bool isProcessing = false;

        // Frame comparison
        private Texture2D baselineFrame; // First frame (background reference)
        private Texture2D previousFrame; // Previous frame for comparison
        private Color[] baselinePixels;
        private Color[] previousPixels;
        private int frameCounter = 0;

        // Motion and stability tracking
        private bool objectPresent = false;
        private float stabilityTimer = 0f;
        private float lastMotionAmount = 0f;
        private string lastDetectedObject = "";
        private float lastProcessTime = 0f;
        private int framesSinceBaselineCapture = 0;
        private bool waitingForReset = false;
        private float peakMotionWhileIdentified = 0f; // Track peak motion for delta removal detection
        private const int BASELINE_STABILIZATION_FRAMES = 5; // Frames to wait after baseline recapture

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

            // Set initial state
            SetState(DetectionState.Initiated);

            if (enableAutomaticDetection)
            {
                if (uiManager != null)
                    uiManager.DisplayStatus("Initiated - Waiting for baseline frame...");
            }
            else
            {
                if (uiManager != null)
                    uiManager.DisplayStatus("Webcam ready. Press 'S' to detect objects.");
            }
        }

        private void Update()
        {
            // Manual trigger with 'S' key (always available)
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

            // Automatic detection system
            if (!enableAutomaticDetection || webcamTexture == null || !webcamTexture.isPlaying)
                return;

            // Increment frame counter
            frameCounter++;

            // Process every N frames for performance
            if (frameCounter % frameSkip != 0)
                return;

            // Wait for webcam to fully initialize
            if (webcamTexture.width < 100)
                return;

            // Capture baseline frame on first update
            if (currentState == DetectionState.Initiated && baselineFrame == null)
            {
                CaptureBaselineFrame();
                SetState(DetectionState.Monitoring);
                return;
            }

            // Main automatic detection loop
            if (!isProcessing)
            {
                ProcessAutomaticDetection();
            }
        }

        /// <summary>
        /// Captures the baseline (background) frame for comparison
        /// </summary>
        private void CaptureBaselineFrame()
        {
            baselineFrame = CaptureFrame();
            if (baselineFrame != null)
            {
                baselinePixels = baselineFrame.GetPixels();
                framesSinceBaselineCapture = 0; // Reset counter for stabilization period
                Debug.Log($"📸 Baseline frame captured ({baselineFrame.width}x{baselineFrame.height}, {baselinePixels.Length} pixels)");

                if (uiManager != null)
                    uiManager.DisplayStatus("Monitoring...");
            }
            else
            {
                Debug.LogError("❌ Failed to capture baseline frame!");
            }
        }

        /// <summary>
        /// Main automatic detection processing logic
        /// </summary>
        private void ProcessAutomaticDetection()
        {
            // Handle pending reset from object removal
            if (currentState == DetectionState.ObjectRemoved && waitingForReset)
            {
                waitingForReset = false;
                ResetToMonitoring();
                return; // Skip processing this frame
            }

            if (currentState == DetectionState.Monitoring ||
                currentState == DetectionState.ObjectDetected ||
                currentState == DetectionState.WaitingForStability ||
                currentState == DetectionState.ObjectIdentified)
            {
                // Capture current frame
                Texture2D currentFrame = CaptureFrame();
                if (currentFrame == null)
                    return;

                Color[] currentPixels = currentFrame.GetPixels();

                // Calculate TWO types of motion:
                // 1. Baseline comparison: detect if object is present (vs empty scene)
                float motionVsBaseline = CompareFrames(baselinePixels, currentPixels);

                // 2. Frame-to-frame comparison: detect if object is moving (for stability)
                float motionVsPrevious = 0f;
                if (previousPixels != null)
                {
                    motionVsPrevious = CompareFrames(previousPixels, currentPixels);
                }

                // Use baseline comparison for detection, frame-to-frame for stability
                float motionAmount = motionVsBaseline;
                lastMotionAmount = motionAmount;

                // Update previous frame for reference
                if (previousFrame != null)
                    Destroy(previousFrame);
                previousFrame = currentFrame;
                previousPixels = currentPixels;

                // State machine logic
                if (currentState == DetectionState.Monitoring)
                {
                    // Increment frame counter since baseline was captured
                    framesSinceBaselineCapture++;

                    // Wait for baseline to stabilize before allowing detection
                    if (framesSinceBaselineCapture < BASELINE_STABILIZATION_FRAMES)
                    {
                        Debug.Log($"[Monitoring] Baseline stabilizing... Frame {framesSinceBaselineCapture}/{BASELINE_STABILIZATION_FRAMES} | Motion: {motionAmount:F4}");
                        return; // Skip detection during stabilization period
                    }

                    // Log motion for debugging - EVERY processed frame for accurate diagnosis
                    Debug.Log($"[Monitoring] Frame #{frameCounter} | Motion: {motionAmount:F4} | Threshold: {motionThreshold:F3}");

                    // Detect if significant motion (object appeared)
                    if (motionAmount > motionThreshold)
                    {
                        objectPresent = true;
                        SetState(DetectionState.ObjectDetected);
                        Debug.Log($"🎯 MOTION DETECTED! Amount: {motionAmount:F4} exceeds threshold: {motionThreshold:F3}");
                    }
                }
                else if (currentState == DetectionState.ObjectDetected)
                {
                    // Start waiting for stability
                    SetState(DetectionState.WaitingForStability);
                    stabilityTimer = 0f;
                    lastProcessTime = Time.time;
                    Debug.Log($"Entering stability wait. Motion: {motionAmount:F3}");
                }
                else if (currentState == DetectionState.WaitingForStability)
                {
                    // Calculate accurate time elapsed since last check
                    float currentTime = Time.time;
                    float deltaTime = currentTime - lastProcessTime;
                    lastProcessTime = currentTime;

                    // Check if motion has stabilized using FRAME-TO-FRAME comparison
                    // (object stopped moving between frames)
                    if (motionVsPrevious < stabilityThreshold)
                    {
                        stabilityTimer += deltaTime;

                        Debug.Log($"[Stability] Frame #{frameCounter} | Frame-to-frame motion: {motionVsPrevious:F4} < {stabilityThreshold:F3} ✓ | Baseline motion: {motionVsBaseline:F4} | Timer: {stabilityTimer:F2}s / {stabilityDuration:F1}s");

                        if (uiManager != null)
                            uiManager.DisplayStatus($"Object Detected - Stabilizing... ({stabilityTimer:F1}s / {stabilityDuration:F1}s)");

                        // Object is stable for required duration
                        if (stabilityTimer >= stabilityDuration)
                        {
                            Debug.Log($"✅ OBJECT STABILIZED - Triggering auto-capture! (Timer: {stabilityTimer:F2}s >= {stabilityDuration:F1}s)");
                            AutoCaptureAndDetect();
                        }
                    }
                    else
                    {
                        // Motion detected again, reset timer
                        Debug.Log($"⚠️ Frame-to-frame motion too high: {motionVsPrevious:F4} >= {stabilityThreshold:F3} | Resetting timer (was {stabilityTimer:F2}s)");
                        stabilityTimer = 0f;
                        if (uiManager != null)
                            uiManager.DisplayStatus("Object Detected - Waiting for stability...");
                    }
                }
                else if (currentState == DetectionState.ObjectIdentified)
                {
                    // Track peak motion while object is identified (for delta removal detection)
                    peakMotionWhileIdentified = Mathf.Max(peakMotionWhileIdentified, motionVsBaseline);

                    // Hybrid removal detection:
                    // Method 1 (Absolute): Motion drops below threshold (fully removed, scene matches baseline)
                    bool absoluteRemoval = motionVsBaseline < removalThreshold;

                    // Method 2 (Delta): Motion drops significantly from peak (object removed/moved, even if some noise remains)
                    float motionDrop = peakMotionWhileIdentified - motionVsBaseline;
                    float dropPercentage = (peakMotionWhileIdentified > 0) ? (motionDrop / peakMotionWhileIdentified) : 0f;
                    bool deltaRemoval = (dropPercentage >= motionDropPercent) && (motionVsBaseline < 0.05f);

                    Debug.Log($"[ObjectIdentified] Motion: {motionVsBaseline:F4} | Peak: {peakMotionWhileIdentified:F4} | Drop: {dropPercentage:F2} ({dropPercentage*100:F0}%) | Absolute: {absoluteRemoval} | Delta: {deltaRemoval}");

                    // Detect removal using EITHER method
                    if (absoluteRemoval || deltaRemoval)
                    {
                        SetState(DetectionState.ObjectRemoved);
                        string reason = absoluteRemoval ? $"absolute ({motionVsBaseline:F4} < {removalThreshold:F3})" : $"delta drop ({dropPercentage*100:F0}% from peak)";
                        Debug.Log($"🔄 OBJECT REMOVED - Detected via {reason}");

                        // Show "No object" message to user
                        if (uiManager != null)
                        {
                            uiManager.DisplayStatus("No object detected");
                            uiManager.DisplayDetectionResult("=== NO OBJECT ===\n\nObject removed from frame.\nWaiting for next object...");
                        }

                        // Set flag to trigger reset on next frame
                        waitingForReset = true;
                    }
                    else
                    {
                        // Log why removal isn't detected (for debugging)
                        if (frameCounter % 30 == 0) // Log every 30 frames to avoid spam
                        {
                            Debug.Log($"[ObjectIdentified] Object still present");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Reset system back to monitoring state
        /// </summary>
        private void ResetToMonitoring()
        {
            // Recapture baseline to account for environmental changes (lighting, camera drift, etc.)
            if (baselineFrame != null)
                Destroy(baselineFrame);

            baselineFrame = CaptureFrame();
            if (baselineFrame != null)
            {
                baselinePixels = baselineFrame.GetPixels();
                Debug.Log($"📸 Baseline recaptured for continuous monitoring ({baselineFrame.width}x{baselineFrame.height})");
            }

            // CRITICAL: Clear previous frame to prevent corruption of next detection cycle
            if (previousFrame != null)
            {
                Destroy(previousFrame);
                previousFrame = null;
            }
            previousPixels = null;

            // Reset state variables
            objectPresent = false;
            stabilityTimer = 0f;
            lastDetectedObject = "";
            peakMotionWhileIdentified = 0f; // Reset peak motion for next detection cycle

            // CRITICAL: Reset frame counter to enable baseline stabilization period
            framesSinceBaselineCapture = 0;

            SetState(DetectionState.Monitoring);

            if (uiManager != null)
                uiManager.DisplayStatus("Monitoring...");

            Debug.Log($"✅ Reset to monitoring - Baseline will stabilize for {BASELINE_STABILIZATION_FRAMES} frames before detection");
        }

        /// <summary>
        /// Compares two frames and returns the percentage of changed pixels
        /// </summary>
        private float CompareFrames(Color[] frame1, Color[] frame2)
        {
            if (frame1 == null || frame2 == null || frame1.Length != frame2.Length)
                return 0f;

            int changedPixels = 0;
            int totalPixels = frame1.Length;

            // Compare each pixel
            for (int i = 0; i < totalPixels; i++)
            {
                // Calculate color difference (using RGB distance)
                float dr = Mathf.Abs(frame1[i].r - frame2[i].r);
                float dg = Mathf.Abs(frame1[i].g - frame2[i].g);
                float db = Mathf.Abs(frame1[i].b - frame2[i].b);

                // Average difference across RGB channels
                float difference = (dr + dg + db) / 3f;

                // Count as changed if difference exceeds threshold
                if (difference > pixelChangeThreshold)
                {
                    changedPixels++;
                }
            }

            // Return percentage of changed pixels
            return (float)changedPixels / (float)totalPixels;
        }

        /// <summary>
        /// Automatically captures and triggers detection when object is stable
        /// </summary>
        private void AutoCaptureAndDetect()
        {
            SetState(DetectionState.Captured);
            CaptureAndDetect();
        }

        /// <summary>
        /// Sets the current detection state and updates UI accordingly
        /// </summary>
        private void SetState(DetectionState newState)
        {
            currentState = newState;

            // Update UI based on state
            if (uiManager != null && !isProcessing)
            {
                switch (newState)
                {
                    case DetectionState.Initiated:
                        uiManager.DisplayStatus("Initiated");
                        break;
                    case DetectionState.Monitoring:
                        uiManager.DisplayStatus("Monitoring...");
                        break;
                    case DetectionState.ObjectDetected:
                        uiManager.DisplayStatus("Object Detected");
                        break;
                    case DetectionState.WaitingForStability:
                        uiManager.DisplayStatus("Object Detected - Waiting for stability...");
                        break;
                    case DetectionState.Captured:
                        uiManager.DisplayStatus("Captured");
                        break;
                    case DetectionState.Analysing:
                        uiManager.DisplayStatus("Analysing...");
                        break;
                    case DetectionState.ObjectIdentified:
                        uiManager.DisplayStatus($"Object: {lastDetectedObject}");
                        break;
                    case DetectionState.ObjectRemoved:
                        uiManager.DisplayStatus("Object Removed");
                        break;
                }
            }

            Debug.Log($"State changed to: {newState}");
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

            // Update state to Analysing
            SetState(DetectionState.Analysing);

            // Capture the current frame
            Texture2D capturedFrame = CaptureFrame();

            if (capturedFrame != null)
            {
                Debug.Log("WebcamObjectDetection: Frame captured, sending to API...");

                if (uiManager != null)
                    uiManager.DisplayStatus("Analysing...");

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

                // Return to monitoring if automatic detection enabled
                if (enableAutomaticDetection)
                {
                    SetState(DetectionState.Monitoring);
                }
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

            // Extract the first detected object name for prefab instantiation
            string primaryObject = ExtractPrimaryObjectName(detectedObjects);
            if (!string.IsNullOrEmpty(primaryObject))
            {
                lastDetectedObject = primaryObject;

                // Try to instantiate matching prefab
                InstantiatePrefabForObject(primaryObject);
            }

            if (uiManager != null)
            {
                // Display both matched items and original detection
                string displayResult = matchedItems + "\n\n--- All Detected Objects ---\n" + detectedObjects;
                uiManager.DisplayDetectionResult(displayResult);

                if (enableAutomaticDetection)
                {
                    uiManager.DisplayStatus($"Object: {lastDetectedObject}");
                }
                else
                {
                    uiManager.DisplayStatus("Detection complete. Press 'S' to detect again.");
                }
            }

            // Update state
            if (enableAutomaticDetection)
            {
                SetState(DetectionState.ObjectIdentified);
                peakMotionWhileIdentified = 0f; // Reset peak motion when entering ObjectIdentified state
            }

            isProcessing = false;
        }

        /// <summary>
        /// Extracts the primary (first) object name from the detection response
        /// </summary>
        private string ExtractPrimaryObjectName(string detectedObjects)
        {
            if (string.IsNullOrEmpty(detectedObjects))
                return "";

            // Try to extract object names from common response formats
            // Look for patterns like "- object_name" or "1. object_name" or just the first word
            string[] lines = detectedObjects.Split('\n');
            foreach (string line in lines)
            {
                string trimmedLine = line.Trim();

                // Skip empty lines and headers
                if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith("=") || trimmedLine.StartsWith("-"))
                    continue;

                // Remove common prefixes (bullets, numbers, etc.)
                string cleaned = trimmedLine
                    .Replace("- ", "")
                    .Replace("• ", "")
                    .Replace("* ", "")
                    .Trim();

                // Remove leading numbers (e.g., "1. ")
                if (cleaned.Length > 2 && char.IsDigit(cleaned[0]) && cleaned[1] == '.')
                {
                    cleaned = cleaned.Substring(2).Trim();
                }

                // Take first word as object name
                if (!string.IsNullOrEmpty(cleaned))
                {
                    string[] words = cleaned.Split(' ');
                    if (words.Length > 0 && !string.IsNullOrEmpty(words[0]))
                    {
                        return words[0].ToLower();
                    }
                }
            }

            return "";
        }

        /// <summary>
        /// Attempts to find and instantiate a prefab matching the detected object name
        /// </summary>
        private void InstantiatePrefabForObject(string objectName)
        {
            if (string.IsNullOrEmpty(objectName))
                return;

            if (detectionPrefabs == null || detectionPrefabs.Length == 0)
            {
                Debug.LogWarning("WebcamObjectDetection: No prefabs assigned for instantiation");
                return;
            }

            // Search for matching prefab (case-insensitive name match)
            GameObject matchingPrefab = null;
            string objectNameLower = objectName.ToLower();

            foreach (GameObject prefab in detectionPrefabs)
            {
                if (prefab != null && prefab.name.ToLower().Contains(objectNameLower))
                {
                    matchingPrefab = prefab;
                    break;
                }
            }

            if (matchingPrefab != null)
            {
                // Calculate spawn position
                Vector3 spawnPosition;
                Quaternion spawnRotation = Quaternion.identity;

                if (prefabParent != null)
                {
                    // Spawn as child of parent object
                    GameObject instance = Instantiate(matchingPrefab, prefabParent);
                    instance.transform.localPosition = spawnOffset;
                    instance.transform.localRotation = Quaternion.identity;

                    Debug.Log($"Instantiated prefab '{matchingPrefab.name}' as child of {prefabParent.name}");
                }
                else
                {
                    // Spawn in front of camera
                    Camera mainCam = Camera.main;
                    if (mainCam != null)
                    {
                        spawnPosition = mainCam.transform.position + (mainCam.transform.forward * spawnDistance) + spawnOffset;
                        spawnRotation = Quaternion.LookRotation(mainCam.transform.forward);
                    }
                    else
                    {
                        // Fallback to origin if no camera found
                        spawnPosition = Vector3.forward * spawnDistance + spawnOffset;
                    }

                    GameObject instance = Instantiate(matchingPrefab, spawnPosition, spawnRotation);
                    Debug.Log($"Instantiated prefab '{matchingPrefab.name}' at position {spawnPosition}");
                }

                if (uiManager != null)
                {
                    uiManager.DisplayStatus($"Object: {objectName} (Prefab spawned)");
                }
            }
            else
            {
                Debug.LogWarning($"No matching prefab found for object: {objectName}");
            }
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

                if (enableAutomaticDetection)
                {
                    uiManager.DisplayStatus("Error occurred. Returning to monitoring...");
                }
                else
                {
                    uiManager.DisplayStatus("Error occurred. Press 'S' to try again.");
                }
            }

            isProcessing = false;

            // Return to monitoring if automatic detection enabled
            if (enableAutomaticDetection)
            {
                Invoke(nameof(ResetToMonitoring), 2.0f);
            }
        }

        private void OnDestroy()
        {
            // Clean up webcam
            if (webcamTexture != null && webcamTexture.isPlaying)
            {
                webcamTexture.Stop();
            }

            // Clean up frame textures
            if (baselineFrame != null)
                Destroy(baselineFrame);
            if (previousFrame != null)
                Destroy(previousFrame);
        }

        private void OnApplicationQuit()
        {
            // Ensure webcam is stopped when application quits
            if (webcamTexture != null && webcamTexture.isPlaying)
            {
                webcamTexture.Stop();
            }

            // Clean up frame textures
            if (baselineFrame != null)
                Destroy(baselineFrame);
            if (previousFrame != null)
                Destroy(previousFrame);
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
