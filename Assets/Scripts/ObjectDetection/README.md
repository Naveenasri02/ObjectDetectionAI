# Unity Webcam Object Detection with Automatic Motion Detection

This system enables real-time object detection in Unity using webcam input with automatic motion-based detection and AI-powered object identification via OpenAI GPT-4o Vision API.

## Features

### Core Features
- **Real-time webcam capture and display**
- **Automatic motion detection** - Detects when new objects appear in camera view
- **Stability detection** - Waits for objects to become stationary before capturing
- **Auto-capture** - Automatically captures and analyzes objects when stable
- **Manual mode** - Press 'S' key to manually capture and analyze frames
- **AI-powered object identification** using OpenAI GPT-4o Vision model
- **Prefab instantiation** - Automatically spawns Unity prefabs matching detected objects
- **State machine UI feedback** - Real-time status updates throughout detection cycle
- **Predefined item matching** - Checks detected objects against a configurable list
- **Clean UI** for displaying detection results
- **Secure API key management** via .env file

### Automatic Detection Workflow

1. **Initiated** - System starts, baseline frame captured
2. **Monitoring** - Continuously monitors webcam for changes
3. **Object Detected** - Significant motion detected (new object appears)
4. **Waiting for Stability** - Monitors until object stops moving
5. **Captured** - Frame captured automatically when stable
6. **Analysing** - Image sent to API for object identification
7. **Object Identified** - Result displayed, prefab spawned if match found
8. **Object Removed** - Detects when object leaves view, returns to monitoring

## Scripts Overview

### 1. EnvLoader.cs
Loads environment variables from the `.env` file at the project root. This ensures API keys and configuration are kept secure and not hardcoded.

### 2. OpenRouterAPI.cs
Handles all communication with the OpenAI Vision API:
- Converts captured images to base64 format
- Sends requests to OpenAI GPT-4o model (with vision capabilities)
- Parses responses and extracts detected objects

### 3. WebcamObjectDetection.cs
**Main controller script with automatic detection capabilities**:
- **Webcam management**: Initialization, capture, and display
- **Motion detection**: Pixel-by-pixel frame comparison to detect changes
- **Stability tracking**: Monitors when detected objects become stationary
- **State machine**: Manages system states (Initiated, Monitoring, Detected, Captured, etc.)
- **Auto-capture**: Automatically triggers detection when object is stable
- **Manual trigger**: 'S' key for manual capture and detection
- **Prefab instantiation**: Spawns matching Unity prefabs for detected objects
- **Frame comparison**: Compares current frame with previous/baseline to detect motion
- **Configurable thresholds**: Motion sensitivity, stability duration, frame skip rate

### 4. DetectionUIManager.cs
Manages all UI elements:
- Displays detection results
- Shows status messages
- Handles error notifications with auto-hide

## Scene Setup Instructions

### Step 1: Create UI Canvas

1. In your **ObjectDetection** scene, create a Canvas:
   - Right-click in Hierarchy → UI → Canvas
   - Set Canvas Scaler to "Scale With Screen Size"
   - Reference Resolution: 1920x1080

### Step 2: Create Webcam Display

1. Inside the Canvas, create a RawImage for webcam feed:
   - Right-click on Canvas → UI → Raw Image
   - Rename to "WebcamDisplay"
   - Set anchors to stretch to fill most of the screen
   - Add Component → Aspect Ratio Fitter
     - Aspect Mode: Fit In Parent

### Step 3: Create UI Panels

#### Status Text (always visible)
1. Right-click on Canvas → UI → TextMeshPro - Text
2. Rename to "StatusText"
3. Position at top of screen
4. Set text: "Initializing..."

#### Result Panel
1. Right-click on Canvas → UI → Panel
2. Rename to "ResultPanel"
3. Add a TextMeshPro child named "DetectionResultText"
4. Configure for displaying multi-line results
5. Initially set ResultPanel to inactive

#### Error Panel
1. Right-click on Canvas → UI → Panel
2. Rename to "ErrorPanel"
3. Set background color to semi-transparent red
4. Add a TextMeshPro child named "ErrorText"
5. Initially set ErrorPanel to inactive

### Step 4: Create Main Controller GameObject

1. Create an empty GameObject in the scene:
   - Right-click in Hierarchy → Create Empty
   - Rename to "ObjectDetectionController"

2. Add all three main scripts:
   - Add Component → OpenRouterAPI
   - Add Component → WebcamObjectDetection
   - Add Component → DetectionUIManager

### Step 5: Wire Up References

#### WebcamObjectDetection Component:
- **Webcam Display**: Drag the WebcamDisplay RawImage
- **API Client**: Drag the ObjectDetectionController (it has OpenRouterAPI)
- **UI Manager**: Drag the ObjectDetectionController (it has DetectionUIManager)

#### DetectionUIManager Component:
- **Detection Result Text**: Drag the DetectionResultText TextMeshPro
- **Status Text**: Drag the StatusText TextMeshPro
- **Error Text**: Drag the ErrorText TextMeshPro
- **Result Panel**: Drag the ResultPanel GameObject
- **Error Panel**: Drag the ErrorPanel GameObject

### Step 6: Configure Detection Prefabs (Optional)

For automatic prefab instantiation:

1. Create or import prefabs you want to spawn when objects are detected
2. Name prefabs to match potential detected objects (e.g., "Car", "Bicycle", "Motorcycle")
3. In the **WebcamObjectDetection** component Inspector:
   - **Detection Prefabs**: Add prefabs to this array
   - **Prefab Parent**: (Optional) Assign a parent transform for spawned prefabs
   - **Spawn Distance**: Distance in front of camera to spawn (default: 1 meter)
   - **Spawn Offset**: Additional position offset for fine-tuning

### Step 7: Configure .env File

The `.env` file should be created at your project root with:

```env
OPENROUTER_API_KEY=sk-or-v1-your-api-key-here
OPENROUTER_MODEL=gpt-4o
OPENROUTER_API_URL=https://api.openai.com/v1/chat/completions
```

**Model Information**: GPT-4o is OpenAI's multimodal vision-language model with advanced visual analysis, object recognition, and scene understanding capabilities.

**Security Note**: The .env file is already added to .gitignore to prevent committing sensitive API keys.

## Usage

### Automatic Detection Mode (Default)

1. **Start the Scene**: Press Play in Unity
2. **Baseline Capture**: System automatically captures baseline frame (background)
   - Status displays: "Initiated - Waiting for baseline frame..."
3. **Monitoring Begins**: System enters monitoring state
   - Status displays: "Monitoring..."
4. **Place Object**: Hold an object in front of the webcam
   - Status displays: "Object Detected"
5. **Wait for Stability**: Keep object still
   - Status displays: "Object Detected - Stabilizing... (X.Xs / 1.5s)"
6. **Auto-Capture**: When stable for 1.5 seconds, frame is automatically captured
   - Status displays: "Captured" then "Analysing..."
7. **View Results**: Detected object name appears in status
   - Status displays: "Object: [name]"
   - Prefab spawns if matching prefab found
8. **Remove Object**: Take object away from camera
   - Status displays: "Object Removed"
   - System returns to "Monitoring..." after 1 second

### Manual Detection Mode

1. **Disable Automatic Detection** in WebcamObjectDetection Inspector
   - Uncheck "Enable Automatic Detection"
2. **Start the Scene**: Press Play in Unity
3. **Wait for Webcam**: The webcam initializes and displays video
4. **Capture & Detect**: Press the **'S'** key on your keyboard
5. **View Results**: Detected objects appear in the Result Panel
6. **Repeat**: Press 'S' again to analyze another frame

## How It Works

### Automatic Detection System

1. **Webcam Initialization**:
   - On Start(), the system detects available webcams
   - Initializes WebCamTexture with requested resolution and FPS
   - Displays live feed on the RawImage component
   - Captures first frame as baseline reference (background)

2. **Continuous Frame Comparison**:
   - Every N frames (configurable via Frame Skip), captures current frame
   - Compares current frame with previous frame pixel-by-pixel
   - Calculates percentage of changed pixels using RGB color difference
   - Motion threshold determines if change is significant enough

3. **Motion Detection**:
   - When pixel changes exceed Motion Threshold (default: 15%), object is detected
   - System transitions from "Monitoring" to "Object Detected" state
   - Begins stability tracking process

4. **Stability Detection**:
   - Continuously monitors motion amount after object detected
   - When motion falls below Stability Threshold (default: 5%), starts timer
   - Timer must reach Stability Duration (default: 1.5s) without interruption
   - If motion detected again during stabilization, timer resets

5. **Auto-Capture Process**:
   - Once stability confirmed, automatically triggers capture
   - Current webcam frame is captured as Texture2D
   - Image is converted to JPEG and base64 encoded
   - State updates to "Captured" then "Analysing"

6. **API Communication**:
   - Base64 image is sent to OpenAI GPT-4o Vision API
   - Prompt asks the AI to identify objects in the image
   - Response is parsed to extract detected object names

7. **Prefab Instantiation**:
   - Primary object name is extracted from API response
   - System searches Detection Prefabs array for name match (case-insensitive)
   - If match found:
     - Prefab spawned as child of Prefab Parent (if assigned)
     - OR spawned 1 meter in front of Main Camera
     - Position adjusted by Spawn Offset

8. **Result Display & Object Removal Detection**:
   - API response is formatted and displayed on the UI
   - System continues monitoring for object removal
   - When frame returns close to baseline, detects object removal
   - Returns to "Monitoring" state to detect next object

## Troubleshooting

### No Webcam Found
- **Issue**: "No webcam devices found!" error
- **Solution**: Ensure a webcam is connected and Unity has permission to access it

### API Key Error
- **Issue**: "API key not found in .env file!"
- **Solution**: Verify `.env` file exists at project root with correct OPENROUTER_API_KEY

### API Request Fails
- **Issue**: Network errors or API errors
- **Solution**:
  - Check internet connection
  - Verify API key is valid
  - Check OpenRouter API status

### UI Not Displaying
- **Issue**: Results not showing on screen
- **Solution**: Verify all UI references are correctly assigned in the Inspector

### Automatic Detection Not Working
- **Issue**: System stays in "Monitoring" and doesn't detect objects
- **Solution**:
  - Ensure "Enable Automatic Detection" is checked
  - Lower the Motion Threshold (try 0.10 or 0.05)
  - Ensure good lighting conditions (poor lighting reduces contrast)
  - Check that webcam is working and showing live feed

### Detection Too Sensitive
- **Issue**: System constantly detects false positives (lighting changes, shadows)
- **Solution**:
  - Increase Motion Threshold (try 0.20 or 0.25)
  - Increase Pixel Change Threshold (try 0.15)
  - Ensure stable lighting conditions
  - Avoid moving camera or background objects

### Object Won't Stabilize
- **Issue**: Stability timer keeps resetting, never captures
- **Solution**:
  - Increase Stability Threshold (try 0.08 or 0.10)
  - Reduce Stability Duration (try 1.0 seconds)
  - Hold object more still
  - Use a stand or surface to stabilize object

### Prefabs Not Spawning
- **Issue**: Object detected but prefab doesn't spawn
- **Solution**:
  - Verify prefabs added to Detection Prefabs array
  - Check prefab names match detected object names
  - Ensure prefabs are valid (not null)
  - Check console for "No matching prefab found" warnings

## Advanced Configuration

### Webcam Settings
In the **WebcamObjectDetection** component Inspector:
- **Requested Width**: Webcam resolution width (default: 1280)
- **Requested Height**: Webcam resolution height (default: 720)
- **Requested FPS**: Webcam frame rate (default: 30)

### Detection Settings
- **Capture Key**: Manual capture key (default: KeyCode.S)
- **Enable Automatic Detection**: Toggle automatic motion detection (default: true)

### Motion Detection Settings
Fine-tune motion detection sensitivity and behavior:

- **Motion Threshold** (0.0 - 1.0): Percentage of pixels that must change to detect object
  - Default: **0.15** (15% of pixels must change)
  - Lower = more sensitive (detects smaller changes)
  - Higher = less sensitive (requires larger changes)

- **Pixel Change Threshold** (0.0 - 1.0): How much a single pixel must change to count
  - Default: **0.1** (10% color difference)
  - Lower = counts subtle color changes
  - Higher = only counts obvious color changes

- **Stability Duration**: Seconds object must be stable before capture
  - Default: **1.5** seconds
  - Lower = faster capture but may capture moving objects
  - Higher = ensures object is completely still

- **Stability Threshold** (0.0 - 1.0): Motion amount to consider "stable"
  - Default: **0.05** (5% pixel changes or less)
  - Lower = requires more stillness
  - Higher = allows some movement during stability

- **Frame Skip**: Process every N frames (performance optimization)
  - Default: **3** (processes every 3rd frame)
  - Lower = more responsive but higher CPU usage
  - Higher = better performance but slower detection

### Prefab Settings
Configure automatic object spawning:

- **Detection Prefabs**: Array of prefabs to spawn when objects detected
  - Prefab names should match potential object names (e.g., "Car", "Phone", "Cup")
  - Case-insensitive substring matching used

- **Prefab Parent**: Optional parent transform for spawned objects
  - If assigned: Prefabs spawn as children with local position = Spawn Offset
  - If null: Prefabs spawn in world space in front of camera

- **Spawn Distance**: Distance in front of camera to spawn (meters)
  - Default: **1.0** meter
  - Only used when Prefab Parent is null

- **Spawn Offset**: Additional position offset (Vector3)
  - Default: **(0, 0, 0)**
  - Useful for adjusting spawn position relative to camera or parent

### Predefined Item List
Configure objects to specifically check for:
- Edit the **Predefined Items** array in Inspector
- Default items: motorcycle, bicycle, helicopter, drum, doll, bubble gun, car
- Results display which items were found vs. not found

### API Settings
In the OpenRouterAPI component:
- **API URL**: Can override .env setting
- **Model Name**: Can override .env setting

### UI Settings
In the DetectionUIManager component:
- **Success Color**: Color for detection results
- **Error Color**: Color for error messages
- **Status Color**: Color for status text
- **Error Display Duration**: How long errors stay visible (default 5s)

## API Reference

### WebcamObjectDetection Public Methods

```csharp
// Manually trigger detection (alternative to 'S' key)
public void TriggerDetection()

// Check if webcam is ready
public bool IsWebcamReady()

// Check if currently processing
public bool IsProcessing()
```

### DetectionUIManager Public Methods

```csharp
// Display detection results
public void DisplayDetectionResult(string detectedObjects)

// Display status message
public void DisplayStatus(string message)

// Display error message
public void DisplayError(string errorMessage)

// Clear all displays
public void ClearAllDisplays()
```

## Performance Considerations

### Frame Processing
- **Frame Skip**: Processing every 3rd frame balances responsiveness vs. CPU usage
  - Lower frame skip = more CPU usage but faster detection
  - Higher frame skip = better performance but slower response
- **Resolution**: Higher webcam resolution = more pixels to compare
  - 1280x720 recommended for balanced performance
  - Lower resolution improves frame comparison speed

### API Calls
- **Image Size**: Larger images take longer to encode and upload
- **Network Speed**: API response time depends on internet connection
- **Processing Lock**: Only one detection can run at a time (prevents spam)
- **Auto-detection**: Minimizes API calls by waiting for stability

### Memory Management
- **Frame Storage**: System stores 2 additional frames (baseline + previous)
- **Texture Cleanup**: Textures properly destroyed in OnDestroy()
- **Prefab Instantiation**: Spawned prefabs remain until manually destroyed

## Security Best Practices

✅ **DO**:
- Keep .env file in .gitignore
- Use environment variables for sensitive data
- Regularly rotate API keys

❌ **DON'T**:
- Hardcode API keys in scripts
- Commit .env file to version control
- Share API keys publicly

## Future Enhancements

Potential improvements:
- **Advanced Motion Detection**:
  - Region-of-interest (ROI) detection
  - Background subtraction algorithms
  - Optical flow for tracking moving objects
- **Enhanced Prefab System**:
  - Multiple prefab variants per object type
  - Automatic prefab rotation/scaling based on detected object size
  - Prefab pooling for performance
- **UI Enhancements**:
  - Visual motion heatmap overlay
  - Stability progress bar
  - Debug visualization of changed pixels
  - UI button for manual capture
- **Detection Improvements**:
  - Multiple object detection in single frame
  - Bounding box visualization
  - Confidence scores from API
  - Object tracking between frames
- **Data Management**:
  - Save captured images to disk
  - Detection history log
  - Export detection data to JSON/CSV
  - Caching for repeated detections
- **AR Integration**:
  - AR Foundation support
  - Spatial anchors for spawned objects
  - Plane detection for proper object placement

## Support

For issues with:
- **Unity Integration**: Check scene setup and component references
- **API Errors**: Verify .env configuration and API key validity
- **Webcam Issues**: Check device permissions and Unity settings

## License

This code is part of the Unity XR Hands Object Detection project.
