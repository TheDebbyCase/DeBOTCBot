using AngleSharp;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using DeBOTCBot.Builders;
using DeBOTCBot.Game;
using DeBOTCBot.Info;
using DeBOTCBot.Serialization;
using DeBOTCBot.Utilities;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Commands.Processors.SlashCommands.ArgumentModifiers;
using DSharpPlus.Commands.Trees;
using DSharpPlus.Entities;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.Net;
using System.Text;
namespace DeBOTCBot.Commands;
[AttributeUsage(AttributeTargets.Method)]
public class HelpAttribute : Attribute
{
    public string HelpText { get; init; }
    public HelpAttribute(string helpText = null)
    {
        if (helpText?.Length is < 1 or > 2000)
        {
            throw new ArgumentOutOfRangeException(nameof(helpText), "The help text for this command must be between 1 and 2000 characters.");
        }
        HelpText = helpText;
    }
}
public static class BOTCCommands
{
    public static async Task BasicResponseCommand(SlashCommandContext context, string response, bool ephemeral = true)
    {
        ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
        info.LogDebug("Running {arg0} command", context.Command.FullName);
        try
        {
            await context.RespondAsync(response, ephemeral);
        }
        catch (Exception exception)
        {
            info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
        }
    }
    [Command("pandemonium")]
    [Description("See info about the game and its creators")]
    [Help]
    public static async Task BOTCPandemoniumCommand(SlashCommandContext context)
    {
        await BasicResponseCommand(context, DeBOTCBot.Disclaimer);
    }
    public class CharacterAutoComplete : IAutoCompleteProvider
    {
        public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
        {
            return await Task.WhenAll(BOTCData.CharacterIds.Concat(await DataStorage.GetCustomCharacterIds(context.Guild.Id)).Where(x => x.Contains(context.UserInput, StringComparison.OrdinalIgnoreCase)).Take(25).Select(async x => await MakeChoice(x, context.Guild.Id)));
        }
        private static async Task<DiscordAutoCompleteChoice> MakeChoice(string id, ulong serverId)
        {
            return new(await DataStorage.GetAnyCharacterName(id, serverId), id);
        }
    }
    public class ScriptAutoComplete : IAutoCompleteProvider
    {
        public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
        {
            return BOTCData.Scripts.Concat(await DataStorage.GetCustomScriptNames(context.Guild.Id)).Where(x => x.Contains(context.UserInput, StringComparison.OrdinalIgnoreCase)).Take(25).Select(x => new DiscordAutoCompleteChoice(x, x));
        }
    }
    public class CustomScriptAutoComplete : IAutoCompleteProvider
    {
        public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
        {
            return (await DataStorage.GetCustomScriptNames(context.Guild.Id)).Where(x => x.Contains(context.UserInput, StringComparison.OrdinalIgnoreCase)).Take(25).Select(x => new DiscordAutoCompleteChoice(x, x));
        }
    }
    public class AuthorAutoComplete : IAutoCompleteProvider
    {
        public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
        {
            return (await DataStorage.GetCustomScriptAuthors(context.Guild.Id)).Where(x => x.Contains(context.UserInput, StringComparison.OrdinalIgnoreCase)).Take(25).Select(x => new DiscordAutoCompleteChoice(x, x));
        }
    }
    public class LobbyAutoComplete : IAutoCompleteProvider
    {
        public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
        {
            return (await DataStorage.GetServerSessions(context.Guild.Id)).Where(x => x.Contains(context.UserInput, StringComparison.OrdinalIgnoreCase)).Take(25).Select(x => new DiscordAutoCompleteChoice(x, x));
        }
    }
    [Command("session")]
    public static class SessionCommands
    {
        [Command("peek")]
        [Description("Peek at a BOTC lobby")]
        [Help("Idk what to tell you 2")]
        public static async Task PeekCommand(SlashCommandContext context, [Description("Session name")][SlashAutoCompleteProvider<LobbyAutoComplete>] string sessionName)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            DiscordMessageBuilder response;
            sessionName = sessionName.Trim();
            bool success = false;
            GameInfo gameInfo;
            try
            {
                gameInfo = await GameInfo.GetGameInfo(sessionName);
                response = await GameInfoBuilder.CreateGameInfoMessage(gameInfo, info.GuildId);
                success = true;
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                response = new DiscordMessageBuilder().WithContent("Not Found!");
                gameInfo = new();
            }
            try
            {
                DiscordMessage message = await context.EditResponseAsync(response);
                if (!success)
                {
                    return;
                }
                await info.AddGameInfoBuilder(message.Id, new(message, gameInfo, 120), true);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("view")]
        [Description("Create message showing current BOTC game data for a specified lobby")]
        [Help("Idk what to tell you 3")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        public static async Task ViewCommand(SlashCommandContext context, [Description("Session name")][SlashAutoCompleteProvider<LobbyAutoComplete>] string sessionName)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];

            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            string ephemeralResponse = "Failed to send game message!";
            DiscordMessageBuilder response;
            GameInfo? gameInfo = null;
            bool success = false;
            sessionName = sessionName.Trim();
            try
            {
                gameInfo = await GameInfo.GetGameInfo(sessionName);
                response = await GameInfoBuilder.CreateGameInfoMessage(gameInfo.Value, info.GuildId, true);
                ephemeralResponse = "Sending game message...";
                success = true;
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                response = null;
            }
            try
            {
                await context.EditResponseAsync(ephemeralResponse);
                if (!success)
                {
                    return;
                }
                DiscordMessage message = await DeBOTCBot.Client.SendMessageAsync(context.Channel, response);
                await info.AddGameInfoBuilder(message.Id, new(message, gameInfo.Value, 120), false);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("clear")]
        [Description("Delete all current game messages")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 4")]
        public static async Task ClearCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            DiscordMessageBuilder response = new DiscordMessageBuilder().WithContent("Something went wrong!");
            try
            {
                ulong[] messageIds = await DataStorage.GetServerGameMessageInfos(info.GuildId);
                DiscordGuild guild = await info.GetServer();
                Dictionary<ulong, DiscordChannel> channelsTemp = [];
                for (int i = 0; i < messageIds.Length; i++)
                {
                    DiscordMessage message;
                    try
                    {
                        ulong messageId = messageIds[i];
                        GameInfoBuilder builder = await info.GetGameInfoBuilder(messageId);
                        if (!channelsTemp.TryGetValue(builder.ChannelId, out DiscordChannel channel))
                        {
                            channel = await guild.GetChannelAsync(builder.ChannelId);
                        }
                        message = await channel.GetMessageAsync(messageId);
                    }
                    catch
                    {
                        continue;
                    }
                    DeBOTCBot.DeleteQueue.Enqueue(message);
                }
                response.Content = "Attempting to delete game messages...";
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
            try
            {
                await context.EditResponseAsync(response);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("html")]
        [Description("Get the raw HTML of a lobby link to a specified session")]
        [Help("Idk what to tell you 5")]
        public static async Task HTMLCommand(SlashCommandContext context, [Description("Session name")][SlashAutoCompleteProvider<LobbyAutoComplete>] string sessionName)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            DiscordMessageBuilder response = new DiscordMessageBuilder().WithContent("Not Found!");
            try
            {
                sessionName = sessionName.Trim();
                using HttpRequestMessage request = DeBUtils.DefaultRequest(sessionName);
                using HttpResponseMessage httpResponse = await DeBOTCBot.ContentHTTP.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                if (httpResponse.IsSuccessStatusCode)
                {
                    using Stream stream = await httpResponse.Content.ReadAsStreamAsync();
                    IHtmlDocument doc = await DeBUtils.DefaultParser.ParseDocumentAsync(stream);
                    response.Content = doc.ToHtml(DeBUtils.DefaultFormatter);
                }
                else
                {
                    DeBOTCBot.Logger.LogError("Failed to get \"{arg0}\" game data! HTTP Response: {arg1}", sessionName, httpResponse.StatusCode);
                }
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
            try
            {
                await context.EditResponseAsync(response);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("remove")]
        [Description("Remove a session name from the list of known sessions")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 6")]
        public static async Task RemoveSessionCommand(SlashCommandContext context, [Description("Session name")][SlashAutoCompleteProvider<LobbyAutoComplete>] string sessionName)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            DiscordMessageBuilder response = new DiscordMessageBuilder().WithContent($"Failed to remove known session \"{sessionName}\"!");
            sessionName = sessionName.Trim();
            try
            {
                if (await DataStorage.RemoveServerSession(info.GuildId, sessionName))
                {
                    response.Content = $"Successfully removed \"{sessionName}\" from known sessions!";
                }
                await context.EditResponseAsync(response);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
        }
    }
    [Command("character")]
    public static class CharacterCommands
    {
        [Command("peek")]
        [Description("Peek at a specified character")]
        [Help("Idk what to tell you 7")]
        public static async Task PeekCommand(SlashCommandContext context, [Description("Character ID (or name)")][SlashAutoCompleteProvider<CharacterAutoComplete>] string characterId, [Description("Alignment")] Alignment alignment = Alignment.None)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            characterId = characterId.Trim();
            try
            {
                Character character = await DataStorage.GetAnyCharacterFromName(characterId, info.GuildId);
                if (character == null || character.Empty)
                {
                    await context.EditResponseAsync($"Could not find character with ID or Name \"{characterId}\"");
                    return;
                }
                bool useAlignment = alignment != Alignment.None;
                if (useAlignment && !character.Team.CanBe(alignment))
                {
                    await context.EditResponseAsync($"Character with ID or Name \"{characterId}\" cannot be alignment \"{alignment}\"");
                    return;
                }
                DiscordMessageBuilder response;
                if (useAlignment)
                {
                    response = await CharacterInfoBuilder.InitialMessage(character, alignment, true);
                }
                else
                {
                    response = await CharacterInfoBuilder.InitialMessage(character, true);
                }
                DiscordMessage message = await context.EditResponseAsync(response);
                CharacterInfoBuilder characterInfo;
                if (useAlignment)
                {
                    characterInfo = new(message, character, alignment);
                }
                else
                {
                    characterInfo = new(message, character);
                }
                await info.AddCharacterInfoBuilder(message.Id, characterInfo, true);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                await context.EditResponseAsync($"Something went wrong while peeking at character with ID \"{characterId}\"");
            }
        }
        [Command("view")]
        [Description("Create message showing data for a specified character")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 8")]
        public static async Task ViewCommand(SlashCommandContext context, [Description("Character ID (or name)")][SlashAutoCompleteProvider<CharacterAutoComplete>] string characterId, [Description("Alignment")] Alignment alignment = Alignment.None)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            characterId = characterId.Trim();
            try
            {
                Character character = await DataStorage.GetAnyCharacterFromName(characterId, info.GuildId);
                if (character == null || character.Empty)
                {
                    await context.EditResponseAsync($"Could not find character with ID or Name \"{characterId}\"");
                    return;
                }
                bool useAlignment = alignment != Alignment.None;
                if (useAlignment && !character.Team.CanBe(alignment))
                {
                    await context.EditResponseAsync($"Character with ID or Name \"{characterId}\" cannot be alignment \"{alignment}\"");
                    return;
                }
                await context.EditResponseAsync("Sending character message...");
                DiscordMessage message = await DeBOTCBot.Client.SendMessageAsync(context.Channel, await CharacterInfoBuilder.InitialMessage(character, false));
                await info.AddCharacterInfoBuilder(message.Id, new(message, character), false);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                await context.EditResponseAsync($"Something went wrong while viewing character with ID or Name \"{characterId}\"");
            }
        }
        [Command("clear")]
        [Description("Delete all current character messages")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 9")]
        public static async Task ClearCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            DiscordMessageBuilder response = new DiscordMessageBuilder().WithContent("Something went wrong!");
            try
            {
                ulong[] messageIds = await DataStorage.GetServerCharacterMessageInfos(info.GuildId);
                DiscordGuild guild = await info.GetServer();
                Dictionary<ulong, DiscordChannel> channelsTemp = [];
                for (int i = 0; i < messageIds.Length; i++)
                {
                    DiscordMessage message;
                    try
                    {
                        ulong messageId = messageIds[i];
                        CharacterInfoBuilder builder = await info.GetCharacterInfoBuilder(messageId);
                        if (builder.Ephemeral)
                        {
                            continue;
                        }
                        if (!channelsTemp.TryGetValue(builder.ChannelId, out DiscordChannel channel))
                        {
                            channel = await guild.GetChannelAsync(builder.ChannelId);
                            channelsTemp.Add(builder.ChannelId, channel);
                        }
                        message = await channel.GetMessageAsync(messageId);
                    }
                    catch
                    {
                        continue;
                    }
                    DeBOTCBot.DeleteQueue.Enqueue(message);
                }
                response.Content = "Attempting to delete character messages...";
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
            try
            {
                await context.EditResponseAsync(response);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
    }
    [Command("script")]
    public static class ScriptCommands
    {
        [Command("peek")]
        [Description("Peek at a specified script")]
        [Help("Idk what to tell you 10")]
        public static async Task PeekCommand(SlashCommandContext context, [Description("Script Name (or ID)")][SlashAutoCompleteProvider<ScriptAutoComplete>] string scriptName, [Description("Script Author")][SlashAutoCompleteProvider<AuthorAutoComplete>] string scriptAuthor = null)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            scriptName = scriptName.Trim();
            try
            {
                ScriptFull script = await DataStorage.GetAnyScript(scriptName, info.GuildId, scriptAuthor);
                if (script == null || script.Script.Empty)
                {
                    await context.EditResponseAsync($"Could not find script with ID or Name \"{scriptName}\"");
                    return;
                }
                DiscordMessage message = await context.EditResponseAsync(await ScriptInfoBuilder.InitialMessage(script, true, script.Script.IsCustom ? info.GuildId : null));
                await info.AddScriptInfoBuilder(message.Id, new(message, script), true);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                await context.EditResponseAsync($"Something went wrong while peeking at script with ID or Name \"{scriptName}\"");
            }
        }
        [Command("view")]
        [Description("Create message showing data for a specified script")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 11")]
        public static async Task ViewCommand(SlashCommandContext context, [Description("Script Name (or ID)")][SlashAutoCompleteProvider<ScriptAutoComplete>] string scriptName, [Description("Script Author")][SlashAutoCompleteProvider<AuthorAutoComplete>] string scriptAuthor = null)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            scriptName = scriptName.Trim();
            try
            {
                ScriptFull script = await DataStorage.GetAnyScript(scriptName, info.GuildId, scriptAuthor);
                if (script == null || script.Script.Empty)
                {
                    await context.EditResponseAsync($"Could not find script with ID or Name \"{scriptName}\"");
                    return;
                }
                await context.EditResponseAsync("Sending script message...");
                DiscordMessage message = await DeBOTCBot.Client.SendMessageAsync(context.Channel, await ScriptInfoBuilder.InitialMessage(script, false, script.Script.IsCustom ? info.GuildId : null));
                await info.AddScriptInfoBuilder(message.Id, new(message, script), false);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                await context.EditResponseAsync($"Something went wrong while viewing script with ID or Name \"{scriptName}\"");
            }
        }
        [Command("clear")]
        [Description("Delete all current script messages")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 12")]
        public static async Task ClearCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            DiscordMessageBuilder response = new DiscordMessageBuilder().WithContent("Something went wrong!");
            try
            {
                ulong[] messageIds = await DataStorage.GetServerScriptMessageInfos(info.GuildId);
                DiscordGuild guild = await info.GetServer();
                Dictionary<ulong, DiscordChannel> channelsTemp = [];
                for (int i = 0; i < messageIds.Length; i++)
                {
                    DiscordMessage message;
                    try
                    {
                        ulong messageId = messageIds[i];
                        ScriptInfoBuilder builder = await info.GetScriptInfoBuilder(messageId);
                        if (builder.Ephemeral)
                        {
                            continue;
                        }
                        if (!channelsTemp.TryGetValue(builder.ChannelId, out DiscordChannel channel))
                        {
                            channel = await guild.GetChannelAsync(builder.ChannelId);
                            channelsTemp.Add(builder.ChannelId, channel);
                        }
                        message = await channel.GetMessageAsync(messageId);
                    }
                    catch
                    {
                        continue;
                    }
                    DeBOTCBot.DeleteQueue.Enqueue(message);
                }
                response.Content = "Attempting to delete character messages...";
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
            try
            {
                await context.EditResponseAsync(response);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("new")]
        [Description("Create or add a new custom script")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 13")]
        public static async Task NewCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            try
            {
                await context.RespondWithModalAsync(EditScriptBuilder.CreateInitialModal());
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("remove")]
        [Description("Remove a specified custom script")]
        [RequirePermissions([DiscordPermission.SendMessages], [DiscordPermission.ManageMessages])]
        [Help("Idk what to tell you 14")]
        public static async Task RemoveCommand(SlashCommandContext context, [Description("Script Name (or ID)")][SlashAutoCompleteProvider<CustomScriptAutoComplete>] string scriptName, [Description("Script Author")][SlashAutoCompleteProvider<AuthorAutoComplete>] string scriptAuthor = null)
        {
            ServerInfo info = DeBOTCBot.Servers[context.Guild.Id];
            info.LogDebug("Running {arg0} command", context.Command.FullName);
            await context.DeferResponseAsync(true);
            scriptName = scriptName.Trim();
            scriptAuthor = scriptAuthor?.Trim();
            try
            {
                string response;
                if (await DataStorage.RemoveCustomScript(info.GuildId, scriptName, scriptAuthor))
                {
                    response = $"Successfully removed script \"{scriptName}";
                }
                else
                {
                    response = $"Could not find script \"{scriptName}";
                }
                if (string.IsNullOrEmpty(scriptAuthor))
                {
                    response += '\"';
                }
                else
                {
                    response += $" by {scriptAuthor}\"";
                }
                await context.EditResponseAsync(response);
            }
            catch (Exception exception)
            {
                info.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
        }
    }
    [Command("app")]
    [RequireApplicationOwner]
    public static class AppCommands
    {
        [Command("html")]
        [Description("Get the raw HTML of any URI")]
        public static async Task TrueHTMLCommand(SlashCommandContext context, [Description("Direct link")] string link)
        {
            await context.DeferResponseAsync(true);
            try
            {
                link = link.Trim();
                if (!Uri.TryCreate(link, UriKind.Absolute, out Uri uri))
                {
                    DeBOTCBot.Logger.LogError("Failed to get HTML from URL \"{arg0}\"!", link);
                    await context.EditResponseAsync("Something went wrong!");
                    return;
                }
                using SocketsHttpHandler handler = new() { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli };
                using HttpClient client = new(handler);
                using HttpResponseMessage httpresponse = await client.HTTPResponse(uri.AbsoluteUri);
                if (!httpresponse.IsSuccessStatusCode)
                {
                    DeBOTCBot.Logger.LogError("Failed to get HTML from URL \"{arg0}\"! HTTP Response: {arg1}", link, httpresponse.ReasonPhrase);
                    await context.EditResponseAsync($"Response failed! ({httpresponse.ReasonPhrase})");
                    return;
                }
                string content = await httpresponse.Content.ReadAsStringAsync();
                IHtmlDocument doc = await DeBUtils.DefaultParser.ParseDocumentAsync(content);
                string html = doc.ToHtml(DeBUtils.DefaultFormatter);
                if (html.Length <= 2000)
                {
                    await context.EditResponseAsync(html);
                    return;
                }
                MemoryStream file = new();
                byte[] bytes = Encoding.UTF8.GetBytes(html);
                await file.WriteAsync(bytes);
                file.Position = 0;
                await context.EditResponseAsync(new DiscordMessageBuilder().EnableV2Components().AddFile("debotc.html", file, AddFileOptions.CloseStream).AddFileComponent(new("attachment://debotc.html", false)));
            }
            catch (Exception exception)
            {
                DeBOTCBot.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
            }
        }
        [Command("end")]
        [Description("End the program")]
        public static async Task EndCommand(SlashCommandContext context, [Description("Backup before shutting down?")] bool backup = true)
        {
            await context.RespondAsync("Shutting down bot...", true);
            await DeBOTCBot.EndProgram(0, backup);
        }
        [Command("test")]
        [Description("Retry Unit Test")]
        public static async Task TestCommand(SlashCommandContext context)
        {
            await context.RespondAsync("Running unit tests...", true);
            await DeBOTCBot.UnitTests();
        }
        [Command("backup")]
        public static class BackupCommands
        {
            [Command("force")]
            [Description("Create a backup of the database")]
            public static async Task BackupCommand(SlashCommandContext context)
            {
                await context.DeferResponseAsync(true);
                bool success = false;
                try
                {
                    success = await DataStorage.CreateBackup();
                }
                catch (Exception exception)
                {
                    DeBOTCBot.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                }
                try
                {
                    string response;
                    if (success)
                    {
                        response = "Successfully backed up the database!";
                    }
                    else
                    {
                        response = "Failed to backup the database!";
                    }
                    await context.EditResponseAsync(response);
                }
                catch (Exception exception)
                {
                    DeBOTCBot.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
                }
            }
            [Command("limit")]
            [Description("Set the maximum number of backups of the database to save")]
            public static async Task BackupLimitCommand(SlashCommandContext context, [Description("New backups limit")] int limit)
            {
                DataStorage.BackupLimit = limit;
                try
                {
                    await context.RespondAsync("Set backup limit to " + DataStorage.BackupLimit + '!');
                }
                catch (Exception exception)
                {
                    DeBOTCBot.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
                }
            }
            [Command("restore")]
            [Description("Restore the database from a backup")]
            public static async Task RestoreCommand(SlashCommandContext context)
            {
                await context.DeferResponseAsync(true);
                DiscordMessageBuilder response = null;
                try
                {
                    response = RestoreBuilder.CreateRestoreMessage();
                }
                catch (Exception exception)
                {
                    DeBOTCBot.Logger.LogError(exception, "Something went wrong while running command \"{arg0}\"", context.Command.FullName);
                }
                try
                {
                    if (response != null)
                    {
                        await context.EditResponseAsync(response);
                    }
                    else
                    {
                        await context.EditResponseAsync("Something went wrong!");
                    }
                }
                catch (Exception exception)
                {
                    DeBOTCBot.Logger.LogError(exception, "Something went wrong while responding to command \"{arg0}\"", context.Command.FullName);
                }
            }
        }
    }
}