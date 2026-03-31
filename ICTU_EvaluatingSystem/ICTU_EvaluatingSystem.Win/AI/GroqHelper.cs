using System.ClientModel;
using System.Configuration;
using OpenAI;
using OpenAI.Chat;

namespace ICTU_EvaluatingSystem.Win.AI
{
    /// <summary>
    /// Shared helper for calling Groq AI via OpenAI-compatible API.
    /// Groq supports OpenAI SDK's ChatClient with its base URL.
    /// </summary>
    internal static class GroqHelper
    {
        private const string GroqBaseUrl = "https://api.groq.com/openai/v1";

        /// <summary>
        /// Default fast & capable Groq model.
        /// llama-3.3-70b-versatile is Groq's best general-purpose model.
        /// For PDF vision tasks use llama-3.2-11b-vision-preview.
        /// </summary>
        public const string DefaultModel = "llama-3.3-70b-versatile";
        public const string VisionModel = "llama-3.2-11b-vision-preview";

        /// <summary>
        /// Creates a Groq ChatClient using OpenAI SDK pointed at Groq endpoint.
        /// </summary>
        public static ChatClient CreateClient(string model = DefaultModel)
        {
            string apiKey = ConfigurationManager.AppSettings["GroqApiKey"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("Groq API Key chưa được cấu hình trong App.config (key: 'GroqApiKey').");

            var credential = new ApiKeyCredential(apiKey);
            var options = new OpenAIClientOptions
            {
                Endpoint = new Uri(GroqBaseUrl)
            };
            return new ChatClient(model, credential, options);
        }

        /// <summary>
        /// Creates a Groq ChatClient using an explicit API key.
        /// </summary>
        public static ChatClient CreateClientWithKey(string apiKey, string model = DefaultModel)
        {
            var credential = new ApiKeyCredential(apiKey);
            var options = new OpenAIClientOptions
            {
                Endpoint = new Uri(GroqBaseUrl)
            };
            return new ChatClient(model, credential, options);
        }

        /// <summary>
        /// Sends a single text prompt and returns the raw response string.
        /// </summary>
        public static async Task<string> CompleteAsync(string prompt, string model = DefaultModel)
        {
            var client = CreateClient(model);
            var messages = new List<ChatMessage> { ChatMessage.CreateUserMessage(prompt) };
            var completion = await client.CompleteChatAsync(messages);
            return completion.Value.Content[0].Text ?? string.Empty;
        }

        /// <summary>
        /// Cleans markdown code fences from AI response if present.
        /// </summary>
        public static string CleanJson(string raw)
        {
            string cleaned = raw.Trim();
            if (cleaned.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring(7);
            else if (cleaned.StartsWith("```"))
                cleaned = cleaned.Substring(3);
            if (cleaned.EndsWith("```"))
                cleaned = cleaned.Substring(0, cleaned.Length - 3);
            return cleaned.Trim();
        }
    }
}
