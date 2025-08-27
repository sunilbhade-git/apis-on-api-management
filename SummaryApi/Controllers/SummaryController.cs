using Microsoft.AspNetCore.Mvc;
// Install the .NET library via NuGet: dotnet add package Azure.AI.OpenAI --prerelease
using Azure;
using Azure.AI.OpenAI;
using OpenAI.Chat;

using static System.Environment;
using System.Text.Json;

namespace SummaryApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SummaryController : ControllerBase
    {
        // POST: api/Summary
        /// <summary>
        /// Summarizes a 911 emergency call transcript in a concise, factual manner suitable for a supervisor report.
        /// </summary>
        /// <param name="transcript">The transcript of the 911 emergency call to summarize.</param>
        /// <returns>A summary of the call suitable for a supervisor report.</returns>
        /// <response code="200">Returns the summary of the transcript.</response>
        /// <response code="400">If the required environment variables are not set or the request is invalid.</response>
        /// <response code="500">If an internal server error occurs.</response>
        [HttpPost]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(object), 400)]
        [ProducesResponseType(typeof(object), 500)]
        public async Task<IActionResult> Post([FromBody] JsonElement payload)
        {
            // Check if payload is empty
            if (payload.ValueKind == JsonValueKind.Undefined || payload.ValueKind == JsonValueKind.Null)
            {
                return BadRequest(new { error = "Invalid request payload." });
            }

            string transcript = payload.GetString();

            // Retrieve the OpenAI endpoint from environment variables
            var endpoint = GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? "https://sunapimaif.openai.azure.com/";
            if (string.IsNullOrEmpty(endpoint))
            {
            return BadRequest(new { error = "Please set the AZURE_OPENAI_ENDPOINT environment variable." });
            }

            var key = GetEnvironmentVariable("AZURE_OPENAI_KEY");
            if (string.IsNullOrEmpty(key))
            {
            return BadRequest(new { error = "Please set the AZURE_OPENAI_KEY environment variable." });
            }

            AzureKeyCredential credential = new AzureKeyCredential(key);

            // Initialize the AzureOpenAIClient
            AzureOpenAIClient azureClient = new(new Uri(endpoint), credential);

            // Initialize the ChatClient with the specified deployment name
            ChatClient chatClient = azureClient.GetChatClient("gpt-4o-mini");

            // List of messages to send
            var messages = new List<ChatMessage>
            {
            new SystemChatMessage(@"You are an AI assistant to 911 Emergency Call Agent supervisor"),
            };

            // Add the user's transcript as a user message to the chat
            messages.Add(new UserChatMessage(
            $"Summarize the following 911 emergency call transcript in a concise, factual manner suitable for a supervisor report. Focus on key events, actions taken, and outcomes. Transcript: {transcript}"
            ));

            // Create chat completion options
            var options = new ChatCompletionOptions
            {
            Temperature = (float)0.7,
            MaxOutputTokenCount = 6553,
            TopP = (float)0.95,
            FrequencyPenalty = (float)0,
            PresencePenalty = (float)0
            };

            try
            {
            // Create the chat completion request
            ChatCompletion completion = await chatClient.CompleteChatAsync(messages, options);

            if (completion != null)
            {
                var summary = JsonSerializer.Serialize(completion, new JsonSerializerOptions() { WriteIndented = true });
                return Ok(new { summary });
            }
            else
            {
                return StatusCode(502, new { error = "No response received from OpenAI." });
            }
            }
            catch (Exception ex)
            {
            return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
