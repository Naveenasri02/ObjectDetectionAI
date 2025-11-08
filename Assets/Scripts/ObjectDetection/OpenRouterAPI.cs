using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ObjectDetection
{
    /// <summary>
    /// Handles communication with the OpenRouter API for object detection using Qwen 2.5 VL 32B Instruct (vision support)
    /// </summary>
    public class OpenRouterAPI : MonoBehaviour
    {
        [Header("API Configuration")]
        [SerializeField] private string apiUrl = "https://openrouter.ai/api/v1/chat/completions";
        [SerializeField] private string modelName = "qwen/qwen2.5-vl-32b-instruct:free";

        private string apiKey;

        private void Awake()
        {
            // Load API key from .env file
            EnvLoader.Load();
            apiKey = EnvLoader.GetVariable("OPENROUTER_API_KEY");

            string envApiUrl = EnvLoader.GetVariable("OPENROUTER_API_URL");
            if (!string.IsNullOrEmpty(envApiUrl))
                apiUrl = envApiUrl;

            string envModel = EnvLoader.GetVariable("OPENROUTER_MODEL");
            if (!string.IsNullOrEmpty(envModel))
                modelName = envModel;

            if (string.IsNullOrEmpty(apiKey))
            {
                Debug.LogError("OpenRouter API: API key not found in .env file!");
            }
            else
            {
                Debug.Log($"OpenRouter API: Initialized with model {modelName}");
            }
        }

        /// <summary>
        /// Detects objects in the provided image texture
        /// </summary>
        /// <param name="imageTexture">The texture containing the image to analyze</param>
        /// <param name="onSuccess">Callback when detection succeeds</param>
        /// <param name="onError">Callback when detection fails</param>
        public void DetectObjects(Texture2D imageTexture, Action<string> onSuccess, Action<string> onError)
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                onError?.Invoke("API key not configured");
                return;
            }

            StartCoroutine(DetectObjectsCoroutine(imageTexture, onSuccess, onError));
        }

        private IEnumerator DetectObjectsCoroutine(Texture2D imageTexture, Action<string> onSuccess, Action<string> onError)
        {
            // Convert texture to base64
            byte[] imageBytes = imageTexture.EncodeToJPG(75);
            string base64Image = Convert.ToBase64String(imageBytes);

            // Create request payload
            var requestData = new
            {
                model = modelName,
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = new object[]
                        {
                            new
                            {
                                type = "text",
                                text = "Analyze this image and identify the main objects you can see. List the detected objects in a clear, concise format. Focus on the most prominent objects in the image."
                            },
                            new
                            {
                                type = "image_url",
                                image_url = new
                                {
                                    url = $"data:image/jpeg;base64,{base64Image}"
                                }
                            }
                        }
                    }
                },
                max_tokens = 500,
                temperature = 0.7
            };

            string jsonPayload = JsonUtility.ToJson(requestData);
            // JsonUtility doesn't handle complex nested objects well, so we'll use manual JSON construction
            jsonPayload = CreateJsonPayload(base64Image);

            Debug.Log("OpenRouter API: Sending request to API...");

            using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();

                // Set headers for OpenRouter API
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", $"Bearer {apiKey}");
                request.SetRequestHeader("HTTP-Referer", "https://unity-object-detection");
                request.SetRequestHeader("X-Title", "Unity Object Detection");

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string responseText = request.downloadHandler.text;
                    Debug.Log($"OpenRouter API: Received response: {responseText}");

                    try
                    {
                        // Parse the response to extract the detected objects
                        string detectedObjects = ParseResponse(responseText);
                        onSuccess?.Invoke(detectedObjects);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"OpenRouter API: Error parsing response: {ex.Message}");
                        onError?.Invoke($"Failed to parse response: {ex.Message}");
                    }
                }
                else
                {
                    string errorMsg = $"API Error: {request.error}\nResponse: {request.downloadHandler.text}";
                    Debug.LogError($"OpenRouter API: {errorMsg}");
                    onError?.Invoke(errorMsg);
                }
            }
        }

        private string CreateJsonPayload(string base64Image)
        {
            // Manual JSON construction for better control over the structure
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append($"\"model\":\"{modelName}\",");
            sb.Append("\"messages\":[{");
            sb.Append("\"role\":\"user\",");
            sb.Append("\"content\":[");
            sb.Append("{\"type\":\"text\",");
            sb.Append("\"text\":\"Analyze this image and identify the main objects you can see. List the detected objects in a clear, concise format. Focus on the most prominent objects in the image.\"},");
            sb.Append("{\"type\":\"image_url\",");
            sb.Append("\"image_url\":{");
            sb.Append($"\"url\":\"data:image/jpeg;base64,{base64Image}\"");
            sb.Append("}}");
            sb.Append("]");
            sb.Append("}],");
            sb.Append("\"max_tokens\":500,");
            sb.Append("\"temperature\":0.7");
            sb.Append("}");
            return sb.ToString();
        }

        private string ParseResponse(string jsonResponse)
        {
            // Parse the OpenRouter API response
            // Expected format: {"choices":[{"message":{"content":"..."}}]}

            try
            {
                // Try to find the content field (with or without space after colon)
                int contentIndex = jsonResponse.IndexOf("\"content\": \"");
                string searchPattern = "\"content\": \"";

                if (contentIndex == -1)
                {
                    // Try without space
                    contentIndex = jsonResponse.IndexOf("\"content\":\"");
                    searchPattern = "\"content\":\"";
                }

                if (contentIndex == -1)
                {
                    Debug.LogWarning("Could not find 'content' field in response");
                    return "No objects detected in the response";
                }

                int startIndex = contentIndex + searchPattern.Length;

                // Find the end of the content string, accounting for escaped quotes
                int endIndex = startIndex;
                while (endIndex < jsonResponse.Length)
                {
                    if (jsonResponse[endIndex] == '"' && (endIndex == startIndex || jsonResponse[endIndex - 1] != '\\'))
                    {
                        break;
                    }
                    endIndex++;
                }

                if (endIndex >= jsonResponse.Length)
                {
                    return "Error parsing response";
                }

                string content = jsonResponse.Substring(startIndex, endIndex - startIndex);

                // Unescape JSON string
                content = content.Replace("\\n", "\n").Replace("\\\"", "\"").Replace("\\\\", "\\");

                return content;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error parsing API response: {ex.Message}");
                return $"Error: {ex.Message}";
            }
        }
    }

    // Helper classes for JSON serialization
    [Serializable]
    public class OpenRouterResponse
    {
        public Choice[] choices;
    }

    [Serializable]
    public class Choice
    {
        public Message message;
    }

    [Serializable]
    public class Message
    {
        public string content;
    }
}
