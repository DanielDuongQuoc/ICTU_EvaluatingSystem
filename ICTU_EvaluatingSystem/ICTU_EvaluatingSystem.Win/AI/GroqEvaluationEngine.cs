using System.Diagnostics;
using System.Text;
using System.Text.Json;
using DevExpress.ExpressApp;
using ICTU_EvaluatingSystem.Module.AIAgent.Contracts;
using ICTU_EvaluatingSystem.Module.BusinessObjects.AIAgent;
using OpenAI.Chat;

namespace ICTU_EvaluatingSystem.Win.AI
{
    /// <summary>
    /// Core AI Scorer & Analyst — lives in .Win because OpenAI NuGet is on .Win.
    ///
    /// Uses Groq (via OpenAI-compatible SDK) to:
    /// 1. Perform RAG: pass LearningMaterial bytes directly as base64 inline context
    /// 2. Compare StudentSubmission vs AnswerKey + Rubric (CLO mapping)
    /// 3. Calculate ProgressDelta vs previous evaluation
    /// 4. Return a strictly structured JSON result matching EvaluationResultDto schema
    /// </summary>
    public class GroqEvaluationEngine
    {
        private const string GroqBaseUrl  = "https://api.groq.com/openai/v1";
        private const string DefaultModel = "llama-3.3-70b-versatile";

        private const string OutputSchemaDescription = @"
Return ONLY a single valid JSON object with EXACTLY these fields (no extra text, no markdown fences):
{
  ""Score"": <float 0-10>,
  ""CriterionScores"": [ { ""Name"": <string>, ""Score"": <float> } ],
  ""CLOAchievement"": [ { ""CLO"": <string>, ""Achieved"": <bool> } ],
  ""Feedback"": <string — detailed markdown>,
  ""Strengths"": <string — bullet list>,
  ""Weaknesses"": <string — bullet list>,
  ""Recommendation"": <string>,
  ""RiskFlag"": <bool — true if student is at significant academic risk>,
  ""ProgressDelta"": <float — Score minus PreviousScore, 0 if no previous>
}";

        private readonly string _apiKey;

        public GroqEvaluationEngine(string groqApiKey)
        {
            if (string.IsNullOrWhiteSpace(groqApiKey))
                throw new ArgumentException("Groq API Key is required.", nameof(groqApiKey));
            _apiKey = groqApiKey;
        }

        public async Task<(EvaluationResultDto Result, ModelExecutionLog Log)> EvaluateAsync(
            AssessmentContextDto context,
            StudentSubmissionDto submission,
            EvaluationJob job,
            CancellationToken ct = default)
        {
            var log = new ModelExecutionLog
            {
                Job = job,
                ModelName = DefaultModel,
                CalledAt = DateTime.UtcNow
            };

            var sw = Stopwatch.StartNew();
            try
            {
                string systemPrompt = BuildSystemPrompt(context, submission);
                string userMessage  = BuildUserMessage(context, submission);

                var credential = new System.ClientModel.ApiKeyCredential(_apiKey);
                var options    = new OpenAI.OpenAIClientOptions { Endpoint = new Uri(GroqBaseUrl) };
                var client     = new ChatClient(DefaultModel, credential, options);

                var messages = new List<ChatMessage>
                {
                    ChatMessage.CreateSystemMessage(systemPrompt),
                    ChatMessage.CreateUserMessage(userMessage)
                };

                log.PromptSnapshot = $"[SYSTEM]\n{systemPrompt[..Math.Min(500, systemPrompt.Length)]}...\n[USER]\n{userMessage[..Math.Min(500, userMessage.Length)]}...";

                var completion = await client.CompleteChatAsync(messages, cancellationToken: ct);

                sw.Stop();
                log.LatencyMs = sw.ElapsedMilliseconds;
                log.Success   = true;

                string rawJson = completion.Value.Content[0].Text ?? string.Empty;
                log.ResponseSnapshot = rawJson.Length > 2000 ? rawJson[..2000] + "..." : rawJson;

                if (completion.Value.Usage != null)
                {
                    log.PromptTokens     = completion.Value.Usage.InputTokenCount;
                    log.CompletionTokens = completion.Value.Usage.OutputTokenCount;
                    log.TotalTokens      = completion.Value.Usage.TotalTokenCount;
                }

                var result = ParseResult(rawJson, submission.PreviousScore);
                return (result, log);
            }
            catch (Exception ex)
            {
                sw.Stop();
                log.LatencyMs    = sw.ElapsedMilliseconds;
                log.Success      = false;
                log.ErrorSummary = ex.Message.Length > 490 ? ex.Message[..490] : ex.Message;
                throw;
            }
        }

        private static string BuildSystemPrompt(AssessmentContextDto ctx, StudentSubmissionDto sub)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are an expert Academic Auditor and Learning Analytics Engine.");
            sb.AppendLine("Evaluate the student submission STRICTLY against the provided Rubric and AnswerKey.");
            sb.AppendLine("Use the LearningMaterial (if provided) as the PRIMARY factual reference.");
            sb.AppendLine();
            sb.AppendLine("## Rules:");
            sb.AppendLine("1. Map each evaluated criterion to the relevant CLO.");
            sb.AppendLine("2. Set RiskFlag=true if Score < 4.0 OR ProgressDelta < -2.0.");
            sb.AppendLine("3. ProgressDelta = current Score - PreviousScore (0 if no previous).");
            sb.AppendLine("4. Feedback must be specific — cite question numbers and exact issues.");
            sb.AppendLine();
            sb.AppendLine("## CLOs:");
            if (ctx.CLOs.Count > 0)
                ctx.CLOs.ForEach(c => sb.AppendLine($"- {c}"));
            else
                sb.AppendLine("- Evaluate holistically.");
            sb.AppendLine();
            sb.AppendLine("## Previous performance:");
            sb.AppendLine(sub.PreviousScore.HasValue
                ? $"Previous Score: {sub.PreviousScore:F1}/10. Summary: {sub.PreviousEvaluationSummary}"
                : "No previous evaluation — set ProgressDelta = 0.");
            sb.AppendLine();
            sb.AppendLine("## Required output format:");
            sb.Append(OutputSchemaDescription);
            return sb.ToString();
        }

        private static string BuildUserMessage(AssessmentContextDto ctx, StudentSubmissionDto sub)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Assessment: {ctx.Title} | Type: {ctx.ExamType} | {ctx.DurationMinutes} min");
            sb.AppendLine();
            sb.AppendLine("## Rubric & Answer Key:");
            sb.AppendLine(ctx.CombinedRubric);
            sb.AppendLine();
            sb.AppendLine($"## Student: {sub.StudentName} ({sub.StudentCode})");
            sb.AppendLine();
            sb.AppendLine("## Essay Answer:");
            sb.AppendLine(string.IsNullOrWhiteSpace(sub.AnswerContent) ? "(none)" : sub.AnswerContent);
            sb.AppendLine();
            sb.AppendLine("## MC Answers JSON:");
            sb.AppendLine(string.IsNullOrWhiteSpace(sub.AnswersJson) ? "(none)" : sub.AnswersJson);

            if (ctx.LearningMaterial?.Length > 0)
            {
                int maxBytes = Math.Min(ctx.LearningMaterial.Length, 45_000);
                string b64 = Convert.ToBase64String(ctx.LearningMaterial, 0, maxBytes);
                sb.AppendLine();
                sb.AppendLine($"## Learning Material RAG ({ctx.LearningMaterialMimeType}, {maxBytes} bytes, base64 excerpt):");
                sb.AppendLine(b64[..Math.Min(6000, b64.Length)]);
            }

            return sb.ToString();
        }

        private static EvaluationResultDto ParseResult(string rawJson, float? previousScore)
        {
            string clean = rawJson.Trim();
            if (clean.StartsWith("```json", StringComparison.OrdinalIgnoreCase)) clean = clean[7..];
            else if (clean.StartsWith("```")) clean = clean[3..];
            if (clean.EndsWith("```")) clean = clean[..^3];
            clean = clean.Trim();

            try
            {
                var opts   = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<EvaluationResultDto>(clean, opts)
                    ?? throw new JsonException("Null deserialization.");

                result.Score = Math.Max(0, Math.Min(10, result.Score));
                if (previousScore.HasValue) result.ProgressDelta = result.Score - previousScore.Value;
                if (result.Score < 4.0f || result.ProgressDelta < -2.0f) result.RiskFlag = true;

                return result;
            }
            catch (JsonException)
            {
                return new EvaluationResultDto
                {
                    Score    = 0,
                    Feedback = $"⚠️ AI output parse error. Raw:\n\n{rawJson}",
                    RiskFlag = true
                };
            }
        }
    }
}
