using OpenAI.Chat;
using OpenAI;

namespace MeetingAssistant.Web.Services
{
    public class AiService
    {
        private readonly ChatClient _client;

        public AiService(IConfiguration configuration)
        {
            var apiKey = configuration["OpenAI:ApiKey"]!;
            var model = configuration["OpenAI:Model"] ?? "gpt-3.5-turbo";
            _client = new ChatClient(model, apiKey);
        }

        public async Task<string> SummarizeTranscriptAsync(string transcript)
        {
            var prompt = $"""
                You are an expert meeting analyst. Analyze the following meeting transcript and provide a concise summary.

                Transcript:
                {transcript}

                Provide a clear, professional summary in 3-5 sentences covering the main topics discussed.
                """;

            var response = await _client.CompleteChatAsync(prompt);
            return response.Value.Content[0].Text;
        }

        public async Task<string> ExtractKeyDecisionsAsync(string transcript)
        {
            var prompt = $"""
                You are an expert meeting analyst. Analyze the following meeting transcript and extract all key decisions made.

                Transcript:
                {transcript}

                List each key decision clearly, one per line, starting with "- ".
                If no decisions were made, respond with "No key decisions identified."
                """;

            var response = await _client.CompleteChatAsync(prompt);
            return response.Value.Content[0].Text;
        }

        public async Task<List<ExtractedActionItem>> ExtractActionItemsAsync(string transcript)
        {
            var prompt = $"""
                You are an expert meeting analyst. Extract all action items from the following meeting transcript.

                Transcript:
                {transcript}

                For each action item, respond in this exact format (one per line):
                TASK: [task description] | ASSIGNEE: [person's name or "Unassigned"] | DUE: [due date or "Not specified"]

                Only include actual tasks and action items, not general discussion points.
                """;

            var response = await _client.CompleteChatAsync(prompt);
            var text = response.Value.Content[0].Text;

            var items = new List<ExtractedActionItem>();
            foreach (var line in text.Split('\n'))
            {
                if (!line.StartsWith("TASK:")) continue;
                var parts = line.Split('|');
                if (parts.Length < 2) continue;

                var task = parts[0].Replace("TASK:", "").Trim();
                var assignee = parts.Length > 1 ? parts[1].Replace("ASSIGNEE:", "").Trim() : "Unassigned";
                var due = parts.Length > 2 ? parts[2].Replace("DUE:", "").Trim() : "Not specified";

                items.Add(new ExtractedActionItem
                {
                    Title = task,
                    AssigneeName = assignee,
                    DueDateText = due
                });
            }

            return items;
        }

        public async Task<string> QueryTranscriptAsync(string transcript, string query)
        {
            var prompt = $"""
                You are an expert meeting analyst. Answer the following question about this meeting transcript.

                Transcript:
                {transcript}

                Question: {query}

                Provide a clear, concise answer based only on the transcript content.
                """;

            var response = await _client.CompleteChatAsync(prompt);
            return response.Value.Content[0].Text;
        }
    }

    public class ExtractedActionItem
    {
        public string Title { get; set; } = string.Empty;
        public string AssigneeName { get; set; } = string.Empty;
        public string DueDateText { get; set; } = string.Empty;
    }
}