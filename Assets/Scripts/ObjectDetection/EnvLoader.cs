using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ObjectDetection
{
    /// <summary>
    /// Utility class to load environment variables from a .env file
    /// </summary>
    public static class EnvLoader
    {
        private static Dictionary<string, string> envVariables = new Dictionary<string, string>();
        private static bool isLoaded = false;

        /// <summary>
        /// Load environment variables from the .env file located at the project root
        /// </summary>
        public static void Load()
        {
            if (isLoaded)
                return;

            string envFilePath = Path.Combine(Application.dataPath, "..", ".env");

            if (!File.Exists(envFilePath))
            {
                Debug.LogWarning($"EnvLoader: .env file not found at {envFilePath}");
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(envFilePath);

                foreach (string line in lines)
                {
                    // Skip empty lines and comments
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                        continue;

                    // Parse key=value pairs
                    int separatorIndex = line.IndexOf('=');
                    if (separatorIndex > 0)
                    {
                        string key = line.Substring(0, separatorIndex).Trim();
                        string value = line.Substring(separatorIndex + 1).Trim();

                        // Remove quotes if present
                        if (value.StartsWith("\"") && value.EndsWith("\""))
                            value = value.Substring(1, value.Length - 2);

                        envVariables[key] = value;
                    }
                }

                isLoaded = true;
                Debug.Log($"EnvLoader: Successfully loaded {envVariables.Count} environment variables");
            }
            catch (Exception ex)
            {
                Debug.LogError($"EnvLoader: Error loading .env file: {ex.Message}");
            }
        }

        /// <summary>
        /// Get an environment variable value by key
        /// </summary>
        /// <param name="key">The environment variable key</param>
        /// <param name="defaultValue">Default value if key not found</param>
        /// <returns>The value or default value</returns>
        public static string GetVariable(string key, string defaultValue = "")
        {
            if (!isLoaded)
                Load();

            return envVariables.TryGetValue(key, out string value) ? value : defaultValue;
        }

        /// <summary>
        /// Check if a specific environment variable exists
        /// </summary>
        public static bool HasVariable(string key)
        {
            if (!isLoaded)
                Load();

            return envVariables.ContainsKey(key);
        }
    }
}
