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
            try
            {
                file = new(filePath, FileMode.Open);
                return await JsonSerializer.DeserializeAsync<T>(file, options);
            }
            catch (Exception exception)
            {
                await ServerInfo.BotLog($"Unable to read file at: \"{filePath}\"");
                await ServerInfo.BotLog(exception);
                return default;
            }
            finally
            {
                if (file != null)
                {
                    await file.DisposeAsync();
                }
            }
        }
        public static string WriteScriptJSON(string name, string[] tokens, string author = null, string logo = null, bool hideTitle = false, string background = null, string almanac = null, string[] bootlegger = null, string[] firstOrder = null, string[] otherOrder = null, CustomScriptToken[] customTokens = null)
        {
            JsonArray array = [JsonSerializer.SerializeToNode(ScriptDetails.Create(name, author, logo, hideTitle, background, almanac, bootlegger, firstOrder, otherOrder), options)];
            if (customTokens != null)
            {
                for (int i = 0; i < customTokens.Length; i++)
                {
                    array.Add(JsonSerializer.SerializeToNode(customTokens[i], options));
                }
            }
            for (int i = 0; i < tokens.Length; i++)
            {
                array.Add(JsonSerializer.SerializeToNode(ScriptToken.Create(BOTCCharacters.TokenToId(tokens[i])), options));
            }
            return array.ToJsonString(new() { WriteIndented = true });
        }
    }
}