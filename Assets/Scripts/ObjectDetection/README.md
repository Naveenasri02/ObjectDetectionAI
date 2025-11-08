# Unity Webcam Object Detection with OpenRouter Qwen2.5 VL

This system enables real-time object detection in Unity using webcam input and the OpenRouter Qwen2.5 VL 32B Instruct AI model with vision capabilities.

## Features

- Real-time webcam capture and display
- Press 'S' key to capture and analyze frames
- AI-powered object detection using Qwen2.5 VL 32B Instruct model (multimodal vision-language model)
- Clean UI for displaying detection results
- Secure API key management via .env file

## Scripts Overview

### 1. EnvLoader.cs
Loads environment variables from the `.env` file at the project root. This ensures API keys and configuration are kept secure and not hardcoded.

### 2. OpenRouterAPI.cs
Handles all communication with the OpenRouter API:
- Converts captured images to base64 format
- Sends requests to Qwen2.5 VL 32B Instruct model (with vision support)
- Parses responses and extracts detected objects

### 3. WebcamObjectDetection.cs
Main controller script:
- Manages webcam initialization and capture
- Handles 'S' key input for triggering detection
- Coordinates between webcam, API, and UI components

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

### Step 6: Configure .env File

The `.env` file should already be created at your project root with:

```env
OPENROUTER_API_KEY=your-api-key-here
OPENROUTER_MODEL=qwen/qwen2.5-vl-32b-instruct:free
OPENROUTER_API_URL=https://openrouter.ai/api/v1/chat/completions
```

**Model Information**: Qwen2.5-VL-32B is a multimodal vision-language model with 32 billion parameters, fine-tuned for enhanced visual analysis, object recognition, and mathematical reasoning. The `:free` version is available at no cost on OpenRouter.

**Security Note**: The .env file is already added to .gitignore to prevent committing sensitive API keys.

## Usage

1. **Start the Scene**: Press Play in Unity
2. **Wait for Webcam**: The webcam should initialize and display video
3. **Capture & Detect**: Press the **'S'** key on your keyboard
4. **View Results**: Detected objects will appear in the Result Panel
5. **Repeat**: Press 'S' again to analyze another frame

## How It Works

1. **Webcam Initialization**:
   - On Start(), the system detects available webcams
   - Initializes WebCamTexture with requested resolution and FPS
   - Displays live feed on the RawImage component

2. **Capture Process**:
   - User presses 'S' key
   - Current webcam frame is captured as Texture2D
   - Image is converted to JPEG and base64 encoded

3. **API Communication**:
   - Base64 image is sent to OpenRouter API
   - Request includes the Qwen2.5 VL 32B Instruct model specification
   - Prompt asks the AI to identify objects in the image

4. **Result Display**:
   - API response is parsed to extract detected objects
   - Results are formatted and displayed on the UI
   - Status messages keep user informed of process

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

## Advanced Configuration

### Webcam Settings
In the WebcamObjectDetection component, you can adjust:
- **Requested Width**: Default 1280
- **Requested Height**: Default 720
- **Requested FPS**: Default 30
- **Capture Key**: Default KeyCode.S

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

- **Image Size**: Larger images take longer to encode and upload
- **Network Speed**: API response time depends on internet connection
- **Processing Lock**: Only one detection can run at a time (prevents spam)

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
- Save captured images to disk
- Display bounding boxes around detected objects
- Support multiple simultaneous object detections
- Add UI button as alternative to keyboard input
- Implement caching for repeated detections
- Add confidence scores for detections

## Support

For issues with:
- **Unity Integration**: Check scene setup and component references
- **API Errors**: Verify .env configuration and API key validity
- **Webcam Issues**: Check device permissions and Unity settings

## License

This code is part of the Unity XR Hands Object Detection project.
