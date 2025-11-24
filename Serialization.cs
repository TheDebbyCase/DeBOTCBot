using System.Text.Json;
using System.Text.Json.Nodes;
namespace DeBOTCBot
{
    public static class Serialization
    {
        internal const string infoFilePath = "D:\\Stuff\\Discord\\Bot Server Info";
        public static readonly JsonSerializerOptions options = new() { IncludeFields = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
        public static async Task ResetDebugLog()
        {
            string filePath = $"{infoFilePath}\\Output.log";
            try
            {
                StreamWriter writer = new(filePath);
                await writer.WriteAsync(string.Empty);
            }
            catch (Exception exception)
            {
                await ServerInfo.BotLog($"Unable to write to file at: \"{filePath}\"");
                await ServerInfo.BotLog(exception);
            }
        }
        public static async Task WriteLog(string source, string message, LogType type = LogType.Info)
        {
            string timeServerString = $"[{DateTime.Now.ToLongTimeString()} {DateTime.Now.ToShortDateString()}] [{type}  :   {source}]";
            StreamWriter writer = File.AppendText($"{infoFilePath}\\Output.log");
            string toWrite = $"{timeServerString} {message.Replace("\n", $"\n{timeServerString}")}\r\n";
            await writer.WriteAsync(toWrite);
            await writer.DisposeAsync();
        }
        public static async Task WriteToFile<T>(string filePath, T objectToWrite) where T : new()
        {
            FileStream file = null;
            try
            {
                file = new(filePath, FileMode.Create);
                await JsonSerializer.SerializeAsync(file, objectToWrite, options);
            }
            catch (Exception exception)
            {
                await ServerInfo.BotLog($"Unable to write to file at: \"{filePath}\"");
                await ServerInfo.BotLog(exception);
            }
            finally
            {
                if (file != null)
                {
                    await file.DisposeAsync();
                }
            }
        }
        public static async ValueTask<T> ReadFromFile<T>(string filePath) where T : new()
        {
            FileStream file = null;
            T result = default;
            try
            {
                file = new(filePath, FileMode.Open);
                result = await JsonSerializer.DeserializeAsync<T>(file, options);
            }
            catch
            {
                await ServerInfo.BotLog($"Unable to read file at: \"{filePath}\"", type: LogType.Error);
            }
            if (file != null)
            {
                await file.DisposeAsync();
            }
            return result;
        }
        public static string WriteScriptJSON(ScriptInfo script)
        {
            JsonArray array = [JsonSerializer.SerializeToNode(ScriptJSONInfo.Create(script), options)];
            foreach (Token token in script.AllTokens.Values)
            {
                if (token is CustomToken)
                {
                    array.Add(JsonSerializer.SerializeToNode(ScriptJSONCustomToken.Create(token as CustomToken), options));
                }
                else
                {
                    array.Add(JsonSerializer.SerializeToNode(ScriptJSONToken.Create(token), options));
                }
            }
            return array.ToJsonString(new() { WriteIndented = true });
        }
    }
}