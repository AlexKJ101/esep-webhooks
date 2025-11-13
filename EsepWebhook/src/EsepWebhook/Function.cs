using System;
using System.IO;
using System.Net.Http;
using System.Text;
using Amazon.Lambda.Core;
using Newtonsoft.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EsepWebhook
{
    public class Function
    {
        private static readonly HttpClient client = new HttpClient();

        public string FunctionHandler(object input, ILambdaContext context)
        {
            context.Logger.LogLine("Lambda invoked");

            context.Logger.LogLine($"Raw input: {input}");

            dynamic json;
            try
            {
                json = JsonConvert.DeserializeObject<dynamic>(input.ToString());
            }
            catch (Exception ex)
            {
                context.Logger.LogLine($"Failed to deserialize input: {ex}");
                return "Deserialization error";
            }

            string issueUrl = json?.issue?.html_url;
            context.Logger.LogLine($"Parsed issue URL: {issueUrl}");

            string payload = JsonConvert.SerializeObject(new
            {
                text = $"Issue Created: {issueUrl}"
            });

            var slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");
            if (string.IsNullOrEmpty(slackUrl))
            {
                context.Logger.LogLine("SLACK_URL environment variable is not set");
                return "SLACK_URL not configured";
            }

            var webRequest = new HttpRequestMessage(HttpMethod.Post, slackUrl)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };

            HttpResponseMessage response;
            try
            {
                response = client.Send(webRequest);
            }
            catch (Exception ex)
            {
                context.Logger.LogLine($"Error sending request to Slack: {ex}");
                return "Error calling Slack";
            }

            var responseText = response.Content.ReadAsStringAsync().Result;

            context.Logger.LogLine($"Slack status: {(int)response.StatusCode} {response.StatusCode}");
            context.Logger.LogLine($"Slack response body: {responseText}");

            return responseText;
        }
    }
}
