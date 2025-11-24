using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using DSharpPlus.Net.Models;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using System.ComponentModel;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Exceptions;
using System.Diagnostics;
using DSharpPlus.Commands.Trees;
using System.Reflection;
using DSharpPlus.Commands.Processors.SlashCommands.ArgumentModifiers;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Text;
namespace DeBOTCBot
{
    public enum LogType
    {
        Info,
        Surpressed,
        Error
    }
    public class ServerSaveInfo
    {
        public ServerSaveInfo() { }
        [JsonConstructor]
        public ServerSaveInfo(Dictionary<string, ScriptInfo> botcScripts, Dictionary<string, CustomToken> customTokens)
        {
            this.botcScripts = botcScripts;
            this.customTokens = customTokens;
        }
        public ServerSaveInfo(ServerInfo info)
        {
            botcScripts = info.botcGame.scripts;
            customTokens = new Dictionary<string, CustomToken>().Merge([..info.botcGame.customTokens.Values]);
        }
        [JsonPropertyName("scripts")]
        public Dictionary<string, ScriptInfo> botcScripts = default;
        [JsonPropertyName("custom")]
        public Dictionary<string, CustomToken> customTokens = default;
    }
    public class ServerInfo(DiscordGuild guild)
    {
        public readonly static Type[] surpressedExceptions = [typeof(NotFoundException), typeof(OperationCanceledException), typeof(TaskCanceledException)];
        public Dictionary<ulong, DiscordMessage> messages = [];
        public Dictionary<ulong, DiscordChannel> channels = [];
        public Dictionary<ulong, DiscordRole> roles = [];
        public Dictionary<ulong, DiscordMember> members = [];
        public bool hasInfo = false;
        public DiscordGuild server = guild;
        public BOTCCharacters botcGame = new();
        public async Task Initialize()
        {
            await Destroy(true);
            await DeBOTCBot.SaveServerInfo(DeBOTCBot.activeServers[server.Id]);
            hasInfo = true;
        }
        public async Task FillSavedValues(ServerSaveInfo savedInfo)
        {
            await Task.Run(() =>
            {
                botcGame.scripts = savedInfo.botcScripts;
                botcGame.Initialize(this);
                hasInfo = true;
            });
        }
        public async Task Destroy(bool refresh = false)
        {
            if (!refresh)
            {
                await DeBOTCBot.SaveServerInfo(this);
            }
            hasInfo = false;
        }
        public static async Task BotLog(string contents, ConsoleColor overrideColour = ConsoleColor.Gray, LogType type = LogType.Info)
        {
            if (type == LogType.Error)
            {
                overrideColour = ConsoleColor.Red;
            }
            if (type != LogType.Surpressed)
            {
                string[] splitLines = contents.Split("\n");
                for (int i = 0; i < splitLines.Length; i++)
                {
                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.Write($"Bot Log: ");
                    Console.ForegroundColor = overrideColour;
                    Console.Write($"{splitLines[i]}\n");
                }
                Console.ForegroundColor = ConsoleColor.Gray;
            }
            await Serialization.WriteLog("Bot Log", contents, type);
        }
        public static async Task BotLog(Exception exception)
        {
            Type exceptionType = exception.GetType();
            if (surpressedExceptions.Contains(exceptionType))
            {
                string exceptionName = exceptionType.ToString().Split('.').Last();
                await BotLog($"Surpressed {exceptionName}", type: LogType.Surpressed);
                return;
            }
            await BotLog($"{exception.GetType()}, {exception.Message}\n{exception.StackTrace}", type: LogType.Error);
        }
        public async Task Log(string contents, ConsoleColor overrideColour = ConsoleColor.Gray, LogType type = LogType.Info)
        {
            if (type == LogType.Error)
            {
                overrideColour = ConsoleColor.Red;
            }
            if (type != LogType.Surpressed)
            {
                string serverString = $"{server.Name}: ";
                string[] splitLines = contents.Split("\n");
                for (int i = 0; i < splitLines.Length; i++)
                {
                    Console.ForegroundColor = ConsoleColor.Magenta;
                    Console.Write(serverString);
                    Console.ForegroundColor = overrideColour;
                    Console.Write($"{splitLines[i]}\n");
                }
                Console.ForegroundColor = ConsoleColor.Gray;
            }
            await Serialization.WriteLog(server.Name, contents, type);
        }
        public async Task Log(Exception exception)
        {
            Type exceptionType = exception.GetType();
            if (surpressedExceptions.Contains(exceptionType))
            {
                string exceptionName = exceptionType.ToString().Split('.').Last();
                await Log($"Surpressed {exceptionName}", type: LogType.Surpressed);
                return;
            }
            await Log($"{exception.GetType()}, {exception.Message}\n{exception.StackTrace}", type: LogType.Error);
        }
        public async Task<ulong> NewMessage(DiscordChannel channel, DiscordMessageBuilder builder)
        {
            ulong id = 0;
            try
            {
                DiscordMessage message = await channel.SendMessageAsync(builder);
                id = message.Id;
                messages.Add(id, message);
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return id;
        }
        public async Task<ulong> NewMessage(DiscordChannel channel, string content)
        {
            return await NewMessage(channel, new DiscordMessageBuilder().WithContent(content));
        }
        public async Task<ulong> NewMessage(ulong channelID, string content)
        {
            return await NewMessage(channelID, new DiscordMessageBuilder().WithContent(content));
        }
        public async Task<ulong> NewMessage(ulong channelID, DiscordMessageBuilder builder)
        {
            if (!channels.TryGetValue(channelID, out DiscordChannel channel))
            {
                return 0;
            }
            return await NewMessage(channel, builder);
        }
        public ulong RegisterMessage(DiscordMessage message)
        {
            messages.TryAdd(message.Id, message);
            return message.Id;
        }
        public async Task<ulong> RegisterMessage(ulong id)
        {
            return RegisterMessage(await GetMessage(id));
        }
        public async Task<bool> DeleteMessage(ulong id)
        {
            if (!messages.TryGetValue(id, out DiscordMessage message))
            {
                return false;
            }
            bool success = true;
            try
            {
                await message.DeleteAsync();
            }
            catch (Exception exception)
            {
                await Log(exception);
                success = false;
            }
            finally
            {
                messages.Remove(id);
            }
            return success;
        }
        public async Task<bool> DeleteMessage(DiscordMessage message)
        {
            return await DeleteMessage(message.Id);
        }
        public async Task<ulong> NewChannel(string name, DiscordChannelType type, DiscordChannel parent = null, Optional<string> topic = default, int? userLimit = null, IEnumerable<DiscordOverwriteBuilder> overwrites = null)
        {
            ulong id = 0;
            try
            {
                DiscordChannel channel = await server.CreateChannelAsync(name, type, parent, topic, userLimit: userLimit, overwrites: overwrites);
                id = channel.Id;
                channels.Add(id, channel);
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return id;
        }
        public async Task<ulong> NewChannel(string name, DiscordChannelType type, ulong parentID, Optional<string> topic = default, int? userLimit = null, IEnumerable<DiscordOverwriteBuilder> overwrites = null)
        {
            if (!channels.TryGetValue(parentID, out DiscordChannel parent))
            {
                return 0;
            }
            return await NewChannel(name, type, parent, topic, userLimit, overwrites);
        }
        public async Task<bool> DeleteChannel(ulong id)
        {
            if (!channels.TryGetValue(id, out DiscordChannel channel))
            {
                return false;
            }
            bool success = true;
            try
            {
                await channel.DeleteAsync();
            }
            catch (Exception exception)
            {
                await Log(exception);
                success = false;
            }
            finally
            {
                channels.Remove(id);
            }
            return success;
        }
        public async Task<bool> DeleteChannel(DiscordChannel channel)
        {
            return await DeleteChannel(channel.Id);
        }
        public async Task<ulong> NewRole(string name, DiscordPermissions? permissions = null, DiscordColor? color = null, bool hoist = false, bool mentionable = false)
        {
            ulong id = 0;
            try
            {
                DiscordRole role = await server.CreateRoleAsync(name, permissions, color, hoist, mentionable);
                id = role.Id;
                roles.Add(id, role);
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return id;
        }
        public async Task<bool> DeleteRole(ulong id)
        {
            if (!roles.TryGetValue(id, out DiscordRole role))
            {
                return false;
            }
            bool success = true;
            try
            {
                await role.DeleteAsync();
            }
            catch (Exception exception)
            {
                await Log(exception);
                success = false;
            }
            finally
            {
                roles.Remove(id);
            }
            return success;
        }
        public async Task<bool> DeleteRole(DiscordRole role)
        {
            return await DeleteRole(role.Id);
        }
        public ulong RegisterChannel(DiscordChannel channel)
        {
            channels.TryAdd(channel.Id, channel);
            return channel.Id;
        }
        public async Task<ulong> RegisterChannel(ulong id)
        {
            return RegisterChannel(await server.GetChannelAsync(id));
        }
        public ulong RegisterRole(DiscordRole role)
        {
            roles.TryAdd(role.Id, role);
            return role.Id;
        }
        public async Task<ulong> RegisterRole(ulong id)
        {
            return RegisterRole(await server.GetRoleAsync(id));
        }
        public ulong RegisterMember(DiscordMember member)
        {
            ulong id = member.Id;
            members.Add(id, member);
            return id;
        }
        public async Task<ulong> RegisterMember(ulong id)
        {
            return RegisterMember(await server.GetMemberAsync(id));
        }
        public bool UnregisterMember(DiscordMember member)
        {
            return members.Remove(member.Id);
        }
        public async Task<bool> UnregisterMember(ulong id)
        {
            return UnregisterMember(await server.GetMemberAsync(id));
        }
        public async Task<DiscordMessage> GetMessage(ulong id, DiscordChannel channel)
        {
            DiscordMessage message = null;
            try
            {
                message = await channel.GetMessageAsync(id);
                messages.TryAdd(id, message);
            }
            catch (Exception exception)
            {
                await Log(exception);
                messages.Remove(id);
            }
            return message;
        }
        public async Task<DiscordMessage> GetMessage(ulong id, ulong channelID = 0)
        {
            if (!messages.TryGetValue(id, out DiscordMessage message))
            {
                DiscordChannel channel = await GetChannel(channelID);
                if (channel != null)
                {
                    message = await GetMessage(id, channel);
                }
            }
            return message;
        }
        public async Task<DiscordChannel> GetChannel(ulong id)
        {
            DiscordChannel channel = null;
            try
            {
                channel = await server.GetChannelAsync(id);
                channels.TryAdd(id, channel);
            }
            catch (Exception exception)
            {
                await Log(exception);
                channels.Remove(id);
            }
            return channel;
        }
        public async Task<DiscordRole> GetRole(ulong id)
        {
            DiscordRole role = null;
            try
            {
                role = await server.GetRoleAsync(id);
                roles.TryAdd(id, role);
            }
            catch (Exception exception)
            {
                await Log(exception);
                roles.Remove(id);
            }
            return role;
        }
        public async Task<DiscordMember> GetMember(ulong id)
        {
            DiscordMember member = null;
            try
            {
                member = await server.GetMemberAsync(id);
                members.TryAdd(id, member);
            }
            catch (Exception exception)
            {
                await Log(exception);
                members.Remove(id);
            }
            return member;
        }
        public async Task<bool> EditMessage(DiscordMessage message, DiscordMessageBuilder builder)
        {
            bool success = false;
            try
            {
                await message.ModifyAsync(builder);
                success = true;
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return success;
        }
        public async Task<bool> EditMessage(ulong id, DiscordMessageBuilder builder)
        {
            return await EditMessage(await GetMessage(id), builder);
        }
        public async Task<bool> EditMessage(DiscordMessage message, string content)
        {
            return await EditMessage(message, new DiscordMessageBuilder().WithContent(content));
        }
        public async Task<bool> EditMessage(ulong id, string content)
        {
            return await EditMessage(await GetMessage(id), content);
        }
        public async Task<bool> EditChannel(DiscordChannel channel, Action<ChannelEditModel> action)
        {
            bool success = false;
            try
            {
                await channel.ModifyAsync(action);
                success = true;
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return success;
        }
        public async Task<bool> EditChannel(ulong id, Action<ChannelEditModel> action)
        {
            return await EditChannel(await GetChannel(id), action);
        }
        public async Task<bool> GiveRole(DiscordMember member, DiscordRole role)
        {
            bool success = false;
            try
            {
                await member.GrantRoleAsync(role);
                success = true;
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return success;
        }
        public async Task<bool> GiveRole(DiscordMember member, ulong roleID)
        {
            return await GiveRole(member, await GetRole(roleID));
        }
        public async Task<bool> GiveRole(ulong memberID, DiscordRole role)
        {
            return await GiveRole(await GetMember(memberID), role);
        }
        public async Task<bool> GiveRole(ulong memberID, ulong roleID)
        {
            return await GiveRole(await GetMember(memberID), await GetRole(roleID));
        }
        public async Task<bool> TakeRole(DiscordMember member, DiscordRole role)
        {
            bool success = false;
            try
            {
                await member.RevokeRoleAsync(role);
                success = true;
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return success;
        }
        public async Task<bool> TakeRole(DiscordMember member, ulong roleID)
        {
            return await TakeRole(member, await GetRole(roleID));
        }
        public async Task<bool> TakeRole(ulong memberID, DiscordRole role)
        {
            return await TakeRole(await GetMember(memberID), role);
        }
        public async Task<bool> TakeRole(ulong memberID, ulong roleID)
        {
            return await TakeRole(await GetMember(memberID), await GetRole(roleID));
        }
        public async Task<bool> EditMember(DiscordMember member, Action<MemberEditModel> action)
        {
            bool success = false;
            try
            {
                await member.ModifyAsync(action);
                success = true;
            }
            catch (Exception exception)
            {
                await Log(exception);
            }
            return success;
        }
        public async Task<bool> EditMember(ulong id, Action<MemberEditModel> action)
        {
            return await EditMember(await GetMember(id), action);
        }
    }
    [Command("app")]
    [RequireApplicationOwner]
    public static class AppCommands
    {
        [Command("end")]
        [Description("Stops the bot")]
        public static async Task EndCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.activeServers[1396921797160472576];
            await context.DeferResponseAsync(true);
            bool end = false;
            try
            {
                if (info.hasInfo)
                {
                    await info.Destroy();
                }
                end = true;
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
            try
            {
                string response = "Command for Debug Server use only!";
                if (context.Guild.Id == 1396921797160472576)
                {
                    response = "Success!";
                }
                await context.RespondRegistered(info, response);
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
            finally
            {
                if (end)
                {
                    Environment.Exit(1);
                }
            }
        }
        [Command("test")]
        public static async Task BOTCTestCommand(SlashCommandContext context, string raw)
        {
            ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
            await context.DeferResponseAsync(true);
            try
            {
                JsonElement json = await JsonSerializer.DeserializeAsync<JsonElement>(new MemoryStream(Encoding.UTF8.GetBytes(raw)));
                JsonElement[] jsonParts = [..json.EnumerateArray()];
                List<string> tokens = [];
                ScriptJSONInfo newScriptJSON = null;
                List<ScriptJSONCustomToken> custom = [];
                foreach (JsonElement part in jsonParts)
                {
                    if (part.TryGetProperty("id", out JsonElement idElement))
                    {
                        string id = idElement.GetString();
                        if (id == "_meta")
                        {
                            if (part.TryGetProperty("name", out JsonElement name))
                            {
                                string author = part.GetPropertyString("author");
                                string logo = part.GetPropertyString("logo");
                                bool hideTitle = part.GetPropertyBool("hideTitle");
                                string background = part.GetPropertyString("background");
                                string almanac = part.GetPropertyString("almanac");
                                string[] bootlegger = part.GetPropertyStringArray("bootlegger");
                                string[] firstNight = part.GetPropertyStringArray("firstNight");
                                string[] otherNight = part.GetPropertyStringArray("otherNight");
                                newScriptJSON = ScriptJSONInfo.Create(name.GetString(), author, logo, hideTitle, background, almanac, bootlegger, firstNight, otherNight);
                            }
                        }
                        else if (part.TryGetProperty("name", out JsonElement name))
                        {
                            CharacterType type;
                            try
                            {
                                type = Enum.Parse<CharacterType>(part.GetPropertyString("team"), true);
                            }
                            catch
                            {
                                continue;
                            }
                            string ability = part.GetPropertyString("ability");
                            if (ability == null)
                            {
                                continue;
                            }
                            List<Jinx> jinxes = [];
                            Nullable<JsonElement> jsonJinxes = part.GetPropertyOrNull("jinxes");
                            if (jsonJinxes.HasValue)
                            {
                                JsonElement[] jsonJinxArray = [..jsonJinxes.Value.EnumerateArray()];
                                foreach (JsonElement jinxElement in jsonJinxArray)
                                {
                                    string jinxID = jinxElement.GetPropertyString("id");
                                    string jinxReason = jinxElement.GetPropertyString("reason");
                                    if (jinxID == null || jinxReason == null)
                                    {
                                        continue;
                                    }
                                    jinxes.Add(Jinx.Create(jinxID, jinxReason));
                                }
                            }
                            List<CharacterIntegration> integrations = [];
                            Nullable<JsonElement> jsonIntegrations = part.GetPropertyOrNull("special");
                            if (jsonIntegrations.HasValue)
                            {
                                JsonElement[] jsonSpecialArray = [..jsonIntegrations.Value.EnumerateArray()];
                                foreach (JsonElement specialElement in jsonSpecialArray)
                                {
                                    SpecialAbilityName abilityName;
                                    SpecialAbilityType abilityType;
                                    try
                                    {
                                        abilityName = Enum.Parse<SpecialAbilityName>(specialElement.GetPropertyString("name"));
                                        abilityType = Enum.Parse<SpecialAbilityType>(specialElement.GetPropertyString("type"));
                                    }
                                    catch
                                    {
                                        continue;
                                    }
                                    object value = specialElement.GetPropertyString("value");
                                    if (int.TryParse((string)value, out int integer))
                                    {
                                        value = integer;
                                    }
                                    GameTime time;
                                    try
                                    {
                                        time = Enum.Parse<GameTime>(specialElement.GetPropertyString("time"));
                                    }
                                    catch
                                    {
                                        time = GameTime.none;
                                    }
                                    GlobalAbility global;
                                    try
                                    {
                                        global = Enum.Parse<GlobalAbility>(specialElement.GetPropertyString("global"));
                                    }
                                    catch
                                    {
                                        global = GlobalAbility.none;
                                    }
                                    integrations.Add(CharacterIntegration.Create(abilityName, abilityType, value, time, global));
                                }
                            }
                            string[] images = part.GetPropertyStringArray("image");
                            string[] reminders = part.GetPropertyStringArray("reminders");
                            string[] remindersGlobal = part.GetPropertyStringArray("remindersGlobal");
                            custom.Add(ScriptJSONCustomToken.Create(id, name.GetString(), type, ability, images, part.GetPropertyString("edition"), part.GetPropertyString("flavor"), part.GetPropertyInt("firstNight"), part.GetPropertyString("firstNightReminder"), part.GetPropertyInt("otherNight"), part.GetPropertyString("otherNightReminder"), reminders, remindersGlobal, part.GetPropertyBool("setup"), jinxes, integrations));
                        }
                        else
                        {
                            tokens.Add(id);
                        }
                    }
                }
                if (newScriptJSON == null)
                {
                    throw new JsonException("Could not find script data");
                }
                List<CustomToken> customTokens = [];
                foreach (ScriptJSONCustomToken token in custom)
                {
                    try
                    {
                        CustomToken newToken = CustomToken.Create(token);
                        CharacterType type = Enum.Parse<CharacterType>(token.team);
                        info.botcGame.customTokens[type].TryAdd(token.name, newToken);
                        customTokens.Add(newToken);
                    }
                    catch
                    {
                        await info.Log($"Could not add custom character \"{token.name}\"", type: LogType.Error);
                    }
                }
                if (!info.botcGame.scripts.TryAdd(newScriptJSON.name, ScriptInfo.Create(info, newScriptJSON, tokens, customTokens)))
                {
                    throw new JsonException("Could not add new script!");
                }
                await context.RespondRegistered(info, $"Successfully added new script!");
            }
            catch (Exception exception)
            {
                await info.Log(exception);
                await context.RespondRegistered(info, $"Failed to add new script!");
            }
        }
    }
    public static class BOTCCommands
    {
        public static readonly Dictionary<string, string> helpResponses = GenerateHelpResponses();
        public static Dictionary<string, string> GenerateHelpResponses()
        {
            Dictionary<string, string> finalDict = [];
            finalDict.Add("help", "Idk what to tell you");
            finalDict.Add("save", "### Required Permission: Administrator\rForces this server's information to save to the bot's database.");
            finalDict.Add("reset", "### Required Permission: Administrator\rForces bot to remove this server's information, resetting to default values.");
            finalDict.Add("pandemonium", "Sends an ephemeral message with links to the official BOTC website and Patreon.");
            finalDict.Add("tokens show", "Sends an ephemeral message with a list of all character tokens, organised by type.");
            finalDict.Add("tokens description", "Sends an ephemeral message with the token description of a specified character token.");
            finalDict.Add("scripts all", "Sends an ephemeral message with a list of all available scripts.");
            finalDict.Add("scripts show", "Sends an ephemeral message with a list of all characters in a specified script, organised by type.");
            finalDict.Add("scripts new", "### Required Permission: Manage Channels\rAdds a new available script, specifying name and tokens to use, then sends an ephemeral message with the script and its tokens, organised by type.");
            finalDict.Add("scripts edit", "### Required Permission: Manage Channels\rAdds and removes specified tokens from an available script, then sends an ephemeral message with successfully added and removed tokens.");
            finalDict.Add("scripts remove", "### Required Permission: Manage Channels\rRemoves a specified, available, script.");
            finalDict.Add("scripts night", "Creates a night order from a specified, available, script, then sends an ephemeral message with each character token, organised by the order they wake at night.");
            finalDict.Add("scripts roll", "Creates a grimoire from a specified, available, script, and number of players, then sends an ephemeral message with a grimoire, with characters organised by type, and a night order sheet.");
            finalDict.Add("scripts default", "### Required Permission: Manage Channels\rResets available scripts to the 3 official scripts.");
            finalDict.Add("scripts build", "### Required Permission: Manage Channels\rStarts a script builder");
            return finalDict;
        }
        public class HelpAutoComplete : SimpleAutoCompleteProvider
        {
            public readonly static DiscordAutoCompleteChoice[] commands = [..helpResponses.Keys.Select((x) => new DiscordAutoCompleteChoice($"/{x}", x))];
            protected override bool AllowDuplicateValues => false;
            protected override SimpleAutoCompleteStringMatchingMethod MatchingMethod => SimpleAutoCompleteStringMatchingMethod.Fuzzy;
            protected override StringComparison Comparison => StringComparison.InvariantCultureIgnoreCase;
            protected override IEnumerable<DiscordAutoCompleteChoice> Choices => commands;
        }
        [Command("help")]
        [Description("Display details for the specified command")]
        public static async Task BOTCHelpCommand(SlashCommandContext context, [Description("Command to get the details for")][SlashAutoCompleteProvider<HelpAutoComplete>] string command)
        {
            ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
            await info.Log($"Running help command for: \"{command}\"");
            await context.DeferResponseAsync(true);
            string response = "Help for this command could not be found!";
            try
            {
                List<string> helpOptions = [..helpResponses.Keys];
                for (int i = 0; i < helpOptions.Count; i++)
                {
                    if (command.AreSimilar(helpOptions[i]))
                    {
                        response = helpResponses[helpOptions[i]];
                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
            try
            {
                await context.RespondRegistered(info, response);
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
        }
        [Command("save")]
        [Description("Force server data to save")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public static async Task ForceSaveCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
            await info.Log("Attempting to save server info");
            await context.DeferResponseAsync(true);
            string response;
            try
            {
                await DeBOTCBot.SaveServerInfo(info);
                response = "Wrote info to file";
                await info.Log(response);
            }
            catch (Exception exception)
            {
                response = "Something went wrong while saving server info!";
                await info.Log(exception);
            }
            try
            {
                await context.RespondRegistered(info, response);
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
        }
        [Command("reset")]
        [Description("Force server data to reset")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public static async Task ForceResetCommand(SlashCommandContext context, [Description("Are you sure?")] bool confirm = false)
        {
            ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
            await info.Log("Attempting to reset server info");
            await context.DeferResponseAsync(true);
            string response;
            try
            {
                if (confirm)
                {
                    await DeBOTCBot.ResetServerInfo(info);
                    response = "Reset server info";
                }
                else
                {
                    response = "Confirm that you'd like to reset server info by setting \"confirm\" to \"true\"";
                    await info.Log(response);
                }
            }
            catch (Exception exception)
            {
                response = "Something went wrong while resetting server info!";
                await info.Log(exception);
            }
            try
            {
                await context.RespondRegistered(info, response);
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
        }
        [Command("pandemonium")]
        [Description("See info about the game and its creators")]
        public static async Task BOTCPandemoniumCommand(SlashCommandContext context)
        {
            ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
            await info.Log("Attempting to show Pandemonium Institute info!");
            await context.DeferResponseAsync(true);
            try
            {
                await context.RespondRegistered(info, DeBOTCBot.Disclaimer);
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
        }
        [Command("tokens")]
        public static class TokenCommands
        {
            public class TokensAutoComplete : IAutoCompleteProvider
            {
                public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
                {
                    try
                    {
                        List<string> tokens = [..BOTCCharacters.allTokens.Keys];
                        return await Task.Run(() => { return tokens.Where((x) => x.StartsWith(context.UserInput, StringComparison.InvariantCultureIgnoreCase)).Select((x) => new DiscordAutoCompleteChoice(x, x)); });
                    }
                    catch (Exception exception)
                    {
                        _ = DeBOTCBot.activeServers[context.Guild.Id].Log(exception);
                    }
                    return [];
                }
            }
            [Command("show")]
            [Description("Display all possible BOTC tokens")]
            public static async Task BOTCShowTokensCommand(SlashCommandContext context)
            {
                ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
                await info.Log("Attempting to show BOTC tokens!");
                await context.DeferResponseAsync(true);
                string response;
                bool splitMessage = false;
                int halfMessage = -1;
                try
                {
                    response = "# Tokens:";
                    CharacterType[] characterTypes = Enum.GetValues<CharacterType>();
                    int loopHalf = (int)MathF.Floor(characterTypes.Length / 2f) - 1;
                    for (int i = 0; i < characterTypes.Length; i++)
                    {
                        CharacterType type = characterTypes[i];
                        response += $"\r## {type}:\r";
                        List<Token> tokensOfType = [.. BOTCCharacters.allTokens.Values.Where((x) => x.characterType == type)];
                        for (int j = 0; j < tokensOfType.Count; j++)
                        {
                            response += tokensOfType[j].characterName;
                            if (j != tokensOfType.Count - 1)
                            {
                                response += ", ";
                            }
                            else if (i == loopHalf)
                            {
                                halfMessage = response.Length;
                            }
                        }
                    }
                    splitMessage = response.Length > 2000;
                }
                catch (Exception exception)
                {
                    response = "Something went wrong while showing BOTC tokens!";
                    await info.Log(exception);
                }
                try
                {
                    if (splitMessage && halfMessage > -1)
                    {
                        await context.RespondRegistered(info, response[..halfMessage]);
                        await context.FollowupRegistered(info, response[halfMessage..], true);
                    }
                    else
                    {
                        await context.RespondRegistered(info, response);
                    }
                }
                catch (Exception exception)
                {
                    await info.Log(exception);
                }

            }
            [Command("description")]
            [Description("Display the description of a specific BOTC token")]
            public static async Task BOTCTokenDescriptionCommand(SlashCommandContext context, [Description("Token to show description of")][SlashAutoCompleteProvider<TokensAutoComplete>] string token)
            {
                ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
                await info.Log($"Attempting to show the description of \"{token}\"!");
                await context.DeferResponseAsync(true);
                string response;
                try
                {
                    if (info.botcGame.TokenExists(token, out string exactToken))
                    {
                        response = $"## {exactToken}:\r{BOTCCharacters.allTokens[exactToken].description}";
                    }
                    else
                    {
                        response = $"Token by name \"{token}\" could not be found!!";
                        await info.Log(response);
                    }
                }
                catch (Exception exception)
                {
                    response = $"Something went wrong while showing the description of \"{token}\"!";
                    await info.Log(exception);
                }
                try
                {
                    await context.RespondRegistered(info, response);
                }
                catch (Exception exception)
                {
                    await info.Log(exception);
                }
            }
        }
        [Command("scripts")]
        public static class ScriptCommands
        {
            public class ScriptsAutoComplete : IAutoCompleteProvider
            {
                public async ValueTask<IEnumerable<DiscordAutoCompleteChoice>> AutoCompleteAsync(AutoCompleteContext context)
                {
                    ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
                    try
                    {
                        Dictionary<string, ScriptInfo> scripts = info.botcGame.scripts;
                        if (scripts != null)
                        {
                            return await Task.Run(() => { return scripts.Keys.Where((x) => x.StartsWith(context.UserInput, StringComparison.InvariantCultureIgnoreCase)).Select((x) => new DiscordAutoCompleteChoice(x, x)); });
                        }
                    }
                    catch (Exception exception)
                    {
                        await info.Log(exception);
                    }
                    return [];
                }
            }
            [Command("all")]
            [Description("Display all available BOTC scripts")]
            public static async Task BOTCScriptAllCommand(SlashCommandContext context)
            {
                ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
                await info.Log("Showing all scripts");
                await context.DeferResponseAsync(true);
                string response;
                try
                {
                    if (info.botcGame.scripts != null && info.botcGame.scripts.Count > 0)
                    {
                        response = "# Scripts:\r## ";
                        string[] scriptNames = [.. info.botcGame.scripts.Keys];
                        for (int i = 0; i < scriptNames.Length; i++)
                        {
                            response += $"{scriptNames[i]}";
                            if (i != scriptNames.Length - 1)
                            {
                                response += ", ";
                            }
                        }
                    }
                    else
                    {
                        response = $"Could not find any scripts!";
                        await info.Log(response);
                    }
                }
                catch (Exception exception)
                {
                    response = $"Something went wrong while displaying available scripts!";
                    await info.Log(exception);
                }
                try
                {
                    await context.RespondRegistered(info, response);
                }
                catch (Exception exception)
                {
                    await info.Log(exception);
                }
            }
            [Command("show")]
            [Description("Display the tokens available in a script")]
            public static async Task BOTCScriptShowCommand(SlashCommandContext context, [Description("The script to see the tokens of")][SlashAutoCompleteProvider<ScriptsAutoComplete>] string script)
            {
                ServerInfo info = DeBOTCBot.activeServers[context.Guild.Id];
                await info.Log($"Showing all tokens in script of name: \"{script}\"");
                await context.DeferResponseAsync(true);
                string response;
                try
                {
                    if (info.botcGame.ScriptExists(script, out string correctedScript))
                    {
                        response = $"## {correctedScript}:";
                        CharacterType[] characterTypes = Enum.GetValues<CharacterType>();
                        ScriptInfo scriptInfo = info.botcGame.scripts[correctedScript];
                        for (int j = 0; j < BOTCCharacters.types.Length; j++)
                        {
                            CharacterType type = BOTCCharacters.types[j];
                            List<Token> tokensOfType = [..scriptInfo.tokens[type].Values];
                            for (int k = 0; k < tokensOfType.Count; k++)
                            {
                                if (k == 0)
                                {
                                    response += $"\r### {type}:\r- ";
                                }
                                response += $"{tokensOfType[k].characterName}";
                                if (k != tokensOfType.Count - 1)
                                {
                                    response += ", ";
                                }
                            }
                        }
                    }
                    else
                    {
                        response = $"Script of name: {script} could not be found!";
                        await info.Log(response);
                    }
                }
                catch (Exception exception)
                {
                    response = $"Something went wrong while displaying the tokens of script of name {script}!";
                    await info.Log(exception);
                }
                try
                {
                    await context.RespondRegistered(info, response);
                }
                catch (Exception exception)
                {
                    await info.Log(exception);
                }
            }
        }
    }
    public class DeBOTCBot
    {
        public const string Disclaimer = "This bot is not associated with official Blood on The Clocktower or Pandemonium Institute, please see the official website and patreon for official tools, information and to show support for the game\r[Blood on The Clocktower Website](https://bloodontheclocktower.com)\r[Blood on The Clocktower Patreon](https://www.patreon.com/botconline)\r-#All token art, description and design belongs to Steven Medway and The Pandemonium Institute";
        public const bool DebugBuild = true;
        public const DiscordIntents Intents = DiscordIntents.Guilds | DiscordIntents.GuildMembers | DiscordIntents.GuildMessages | DiscordIntents.MessageContents | DiscordIntents.GuildVoiceStates;
        public static readonly Dictionary<ulong, ServerInfo> activeServers = [];
        public static DiscordClient Client;
        public static async Task Main()
        {
            Trace.Listeners.Add(new ConsoleTraceListener());
            await ServerInfo.BotLog("deBOTCBot Started!");
            string token = Environment.GetEnvironmentVariable("DISCORD_TOKEN");
            if (string.IsNullOrWhiteSpace(token))
            {
                await ServerInfo.BotLog("DISCORD_TOKEN was null!");
                Environment.Exit(1);
                return;
            }
            await Serialization.ResetDebugLog();
            DiscordClientBuilder builder = DiscordClientBuilder.CreateDefault(token, Intents);
            builder.ConfigureEventHandlers(b => b
            .HandleMessageDeleted(MessageDeleted)
            .HandleChannelDeleted(ChannelDeleted)
            .HandleGuildRoleDeleted(RoleDeleted)
            .HandleGuildMemberRemoved(MemberLeft)
            .HandleGuildCreated(JoinedServer)
            .HandleComponentInteractionCreated(Interaction)
            .HandleGuildDeleted(LeftServer)
            .HandleGuildUnavailable(ServerUnavailable)
            .HandleGuildAvailable(ServerAvailable)
            .HandleZombied(ConnectionZombied))
            .UseInteractivity(new InteractivityConfiguration() { ResponseBehavior = DSharpPlus.Interactivity.Enums.InteractionResponseBehavior.Ack, Timeout = TimeSpan.FromSeconds(30) })
            .UseCommands(CommandsAction)
            /*.DisableDefaultLogging()*/;
            Client = builder.Build();
            await Client.ConnectAsync(new DiscordActivity("Blood on The Clocktower", DiscordActivityType.Playing), DiscordUserStatus.Online);
            await Task.Delay(-1);
        }
        public static void CommandsAction(IServiceProvider serviceProvider, CommandsExtension extension)
        {
            try
            {
                Type[] commandContainers = [typeof(AppCommands), typeof(BOTCCommands)];
                List<CommandBuilder> builders = [];
                for (int i = 0; i < commandContainers.Length; i++)
                {
                    builders.AddRange(CommandsFromType(commandContainers[i], DebugBuild));
                }
                if (DebugBuild)
                {
                    _ = DebugCommandsLoop(builders);
                }
                extension.AddCommands(builders);
            }
            catch (Exception exception)
            {
                _ = ServerInfo.BotLog(exception);
            }
        }
        public static List<CommandBuilder> CommandsFromType(Type type, bool debug = false)
        {
            if (type.GetCustomAttribute<CommandAttribute>() != null)
            {
                CommandBuilder newBuilder = CommandBuilder.From(type);
                if (debug)
                {
                    newBuilder.WithGuildIds([1396921797160472576]);
                }
                return [newBuilder];
            }
            List<CommandBuilder> builders = [];
            MethodInfo[] mainMethods = type.GetMethods();
            for (int i = 0; i < mainMethods.Length; i++)
            {
                MethodInfo method = mainMethods[i];
                if (method.GetCustomAttribute<CommandAttribute>() != null)
                {
                    CommandBuilder newBuilder = CommandBuilder.From(method);
                    if (debug)
                    {
                        newBuilder.WithGuildIds([1396921797160472576]);
                    }
                    builders.Add(newBuilder);
                }
            }
            Type[] nestedTypes = type.GetNestedTypes();
            for (int i = 0; i < nestedTypes.Length; i++)
            {
                Type nestedType = nestedTypes[i];
                
                if (nestedType.GetCustomAttribute<CommandAttribute>() != null)
                {
                    CommandBuilder newBuilder = CommandBuilder.From(nestedType);
                    if (debug)
                    {
                        newBuilder.WithGuildIds([1396921797160472576]);
                    }
                    builders.Add(newBuilder);
                }
                else
                {
                    builders.AddRange(CommandsFromType(nestedType));
                }
            }
            return builders;
        }
        public static async Task DebugCommandsLoop(List<CommandBuilder> builders)
        {
            for (int i = 0; i < builders.Count; i++)
            {
                CommandBuilder builder = builders[i];
                string debugLine = $"Command name: \"{builder}\", ";
                if (builder.Method == null)
                {
                    debugLine += "nested";
                }
                else
                {
                    debugLine += $"method: {builder.Method.Name}";
                }
                if (builder.Subcommands != null && builder.Subcommands.Count > 0)
                {
                    debugLine += $", subcommands: {builder.Subcommands.Count}";
                }
                if (builder.Attributes != null && builder.Attributes.Count > 0)
                {
                    debugLine += ", attributes: ";
                    for (int j = 0; j < builder.Attributes.Count; j++)
                    {
                        if (j != 0)
                        {
                            debugLine += ", ";
                        }
                        debugLine += $"\"{builder.Attributes[j]}\"";
                    }
                }
                if (builder.Parameters != null && builder.Parameters.Count > 0)
                {
                    debugLine += ", parameters: ";
                    for (int j = 0; j < builder.Parameters.Count; j++)
                    {
                        if (j != 0)
                        {
                            debugLine += ", ";
                        }
                        debugLine += $"{builder.Parameters[j].Type} - \"{builder.Parameters[j].Name}\"";
                    }
                }
                await ServerInfo.BotLog(debugLine, ConsoleColor.DarkGreen);
                await DebugCommandsLoop(builder.Subcommands);
            }
        }
        public static async Task SaveServerInfo(ServerInfo info)
        {
            await info.Log("Saving server info");
            await Serialization.WriteToFile($"{Serialization.infoFilePath}\\{info.server.Id}.json", new ServerSaveInfo(info));
        }
        public static async Task ResetServerInfo(ServerInfo info)
        {
            await info.Log("Resetting server info");
            ServerInfo newInfo = new(info.server);
            activeServers[info.server.Id] = newInfo;
            await SaveServerInfo(newInfo);
        }
        public static async Task<ServerSaveInfo> GetSavedInfo(ulong id)
        {
            return await Serialization.ReadFromFile<ServerSaveInfo>($"{Serialization.infoFilePath}\\{id}.json");
        }
        public static async Task InitializeServer(DiscordGuild guild)
        {
            try
            {
                ulong id = guild.Id;
                ServerInfo info = new(guild);
                ServerSaveInfo saveInfo = await GetSavedInfo(id);
                saveInfo ??= new(info);
                await info.FillSavedValues(saveInfo);
                activeServers.Add(id, info);
            }
            catch (Exception exception)
            {
                await ServerInfo.BotLog($"Failed to load server: \"{guild.Name}\"");
                await ServerInfo.BotLog(exception);
            }
        }
        public static async Task Interaction(DiscordClient client, ComponentInteractionCreatedEventArgs args)
        {
            if (!args.Id.StartsWith("deB_BOTC"))
            {
                return;
            }
            ServerInfo info = activeServers[args.Guild.Id];
            string id = args.Id["deB_BOTC".Length..];
            await info.Log($"Button Pressed with ID: \"{id}\"");
            string[] validTypes = ["Builder"];
            string type = string.Empty;
            for (int i = 0; i < validTypes.Length; i++)
            {
                if (id.StartsWith(validTypes[i]))
                {
                    type = validTypes[i];
                    break;
                }
            }
            if (type != string.Empty)
            {
                switch (type)
                {
                    case "Builder":
                        {
                            await BuilderButton(info, id["Builder".Length..], args);
                            break;
                        }
                }
            }
            if (args.Interaction.ResponseState == DiscordInteractionResponseState.Unacknowledged)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
            }
            else if (args.Interaction.ResponseState == DiscordInteractionResponseState.Replied)
            {
                info.RegisterMessage(await args.Interaction.GetOriginalResponseAsync());
            }
        }
        public static async Task BuilderButton(ServerInfo info, string id, ComponentInteractionCreatedEventArgs args)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
        }
        public static async Task MessageDeleted(DiscordClient client, MessageDeletedEventArgs args)
        {
            await Task.Run(() =>
            {
                ServerInfo info = activeServers[args.Guild.Id];
                info.messages.Remove(args.Message.Id);
            });
        }
        public static async Task ChannelDeleted(DiscordClient client, ChannelDeletedEventArgs args)
        {
            await Task.Run(() =>
            {
                activeServers[args.Guild.Id].channels.Remove(args.Channel.Id);
            });
        }
        public static async Task RoleDeleted(DiscordClient client, GuildRoleDeletedEventArgs args)
        {
            await Task.Run(() =>
            {
                activeServers[args.Guild.Id].roles.Remove(args.Role.Id);
            });
        }
        public static async Task MemberLeft(DiscordClient client, GuildMemberRemovedEventArgs args)
        {
            await Task.Run(() =>
            {
                activeServers[args.Guild.Id].members.Remove(args.Member.Id);
            });
        }
        public static async Task JoinedServer(DiscordClient client, GuildCreatedEventArgs args)
        {
            DiscordGuild guild = args.Guild;
            await ServerInfo.BotLog($"Joined server: \"{guild.Name}\"");
            await InitializeServer(guild);
        }
        public static async Task LeftServer(DiscordClient client, GuildDeletedEventArgs args)
        {
            ulong id = args.Guild.Id;
            ServerInfo info = activeServers[id];
            try
            {
                await SaveServerInfo(info);
                activeServers.Remove(id);
            }
            catch (Exception exception)
            {
                await info.Log(exception);
            }
        }
        public static async Task ServerUnavailable(DiscordClient client, GuildUnavailableEventArgs args)
        {
            DiscordGuild guild = args.Guild;
            ulong id = guild.Id;
            await ServerInfo.BotLog($"Server: \"{guild.Name}\" is unavailable!");
            activeServers.TryGetValue(id, out ServerInfo info);
            try
            {
                if (info != null)
                {
                    await SaveServerInfo(info);
                    activeServers.Remove(id);
                }
            }
            catch (Exception exception)
            {
                if (info != null)
                {
                    await info.Log(exception);
                }
                else
                {
                    await ServerInfo.BotLog($"Error occurred as server \"{guild.Name}\" became unavailable!");
                    await ServerInfo.BotLog(exception);
                }
            }
        }
        public static async Task ServerAvailable(DiscordClient client, GuildAvailableEventArgs args)
        {
            DiscordGuild guild = args.Guild;
            ulong id = guild.Id;
            await ServerInfo.BotLog($"Server: \"{guild.Name}\" is available!");
            activeServers.TryGetValue(id, out ServerInfo info);
            try
            {
                if (info == null)
                {
                    await InitializeServer(guild);
                }
                else
                {
                    ServerSaveInfo saveInfo = await GetSavedInfo(id);
                    saveInfo ??= new(info);
                    await info.FillSavedValues(saveInfo);
                }
            }
            catch (Exception exception)
            {
                if (info != null)
                {
                    await info.Log(exception);
                }
                else
                {
                    await ServerInfo.BotLog($"Error occurred as server \"{guild.Name}\" became available!");
                    await ServerInfo.BotLog(exception);
                }
            }
        }
        public static async Task ConnectionZombied(DiscordClient client, ZombiedEventArgs args)
        {
            await ServerInfo.BotLog($"Connection zombied!");
            List<ulong> serverIDs = [..activeServers.Keys];
            for (int i = 0; i < serverIDs.Count; i++)
            {
                ulong id = serverIDs[i];
                ServerInfo info = activeServers[id];
                try
                {
                    await SaveServerInfo(info);
                }
                catch (Exception exception)
                {
                    await info.Log(exception);
                }
            }
            activeServers.Clear();
        }
        public static string GenerateNightOrderMessage(string[] scriptNames, out bool split, out int half)
        {
            string finalString = "## Night 0 Order:\r";
            List<Token> scriptTokens = [..BOTCCharacters.allTokens.Values.Where((x) => scriptNames.Contains(x.characterName) && (x.firstOrder != -1 || x.otherOrder != -1))];
            scriptTokens.Sort((x, y) => x.firstOrder.CompareTo(y.firstOrder));
            int tokenNo = 1;
            for (int i = 0; i < scriptTokens.Count; i++)
            {
                Token token = scriptTokens[i];
                if (token.firstOrder == -1)
                {
                    continue;
                }
                finalString += $"**{tokenNo} - {token.characterName}**: {BOTCCharacters.firstNightOrder[token.firstOrder].Item2}\r";
                tokenNo++;
            }
            half = finalString.Length;
            finalString += "\r## Other Nights Order:\r";
            scriptTokens.Sort((x, y) => x.otherOrder.CompareTo(y.otherOrder));
            tokenNo = 1;
            for (int i = 0; i < scriptTokens.Count; i++)
            {
                Token token = scriptTokens[i];
                if (token.otherOrder == -1)
                {
                    continue;
                }
                finalString += $"**{tokenNo} - {token.characterName}**: {BOTCCharacters.otherNightOrder[token.otherOrder].Item2}\r";
                tokenNo++;
            }
            split = finalString.Length > 2000;
            return finalString;
        }
        public static int Iterate(int count, int index, bool clock = true)
        {
            if (clock)
            {
                index++;
            }
            else
            {
                index--;
            }
            if (index >= count)
            {
                index = 0;
            }
            else if (index < 0)
            {
                index = count - 1;
            }
            return index;
        }
    }
}