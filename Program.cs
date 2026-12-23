using DeBOTCBot.Builders;
using DeBOTCBot.Commands;
using DeBOTCBot.Game;
using DeBOTCBot.Info;
using DeBOTCBot.Serialization;
using DeBOTCBot.Utilities;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Commands.Trees;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text;
namespace DeBOTCBot;
public static class DeBOTCBot
{
    public const string Disclaimer = "This bot is not associated with the Blood on The Clocktower trademark or The Pandemonium Institute, please see the official website and patreon for official tools, information and to show support for the game\r[Blood on The Clocktower Website](https://bloodontheclocktower.com)\r[Blood on The Clocktower Patreon](https://www.patreon.com/botconline)\r-# All token art, description and design belongs to Steven Medway and The Pandemonium Institute";
    public const DiscordIntents Intents = DiscordIntents.Guilds | DiscordIntents.GuildMessages | DiscordIntents.MessageContents;
    internal static ulong? DebugId { get; private set; }
    internal static ConcurrentDictionary<ulong, ServerInfo> Servers { get; } = [];
    internal static ConcurrentQueue<DiscordMessage> DeleteQueue { get; } = [];
    internal static DiscordClient Client { get; private set; }
    internal static HttpClient AppHTTP { get; private set; }
    internal static HttpClient ContentHTTP { get; private set; }
    internal static MemoryCache Cache { get; private set; }
    internal static PeriodicTimer LoopTimer { get; private set; }
    internal static ILogger Logger { get; private set; }
    private static async Task Main()
    {
        #if DEBUG
            if (ulong.TryParse(Environment.GetEnvironmentVariable("DEBUG_ID"), out ulong id))
            {
                DebugId = id;
            }
        #endif
        await BOTCLoggerProvider.ResetOutputLog();
        Logger = BOTCLoggerProvider.Instance.CreateLogger("Bot Log");
        string token = await GetToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            Logger.LogError("DISCORD_TOKEN was invalid!");
            await EndProgram(1);
            return;
        }
        if (!await DataStorage.Initialize())
        {
            Logger.LogError("Failed to make SQL connection!");
            await EndProgram(1);
            return;
        }
        DiscordClientBuilder builder = DiscordClientBuilder.CreateDefault(token, Intents)
        .ConfigureEventHandlers(x => x
        .HandleGuildCreated(JoinedServer)
        .HandleComponentInteractionCreated(Interaction)
        .HandleModalSubmitted(ModalSubmission)
        .HandleMessageDeleted(MessageDeleted)
        .HandleGuildDeleted(LeftServer)
        .HandleGuildAvailable(ServerAvailable))
        .UseInteractivity(new InteractivityConfiguration() { ResponseBehavior = DSharpPlus.Interactivity.Enums.InteractionResponseBehavior.Ack, Timeout = TimeSpan.FromSeconds(30) })
        .UseCommands(CommandsAction, DebugId.HasValue ? new() { DebugGuildId = DebugId.Value } : null)
        .ConfigureLogging(x => x.AddProvider(BOTCLoggerProvider.Instance))
        .ConfigureServices(x =>
        {
            x.AddMemoryCache().ConfigureHttpClientDefaults(y => { y.UseSocketsHttpHandler((z, w) => { z.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli; }); });
            x.AddHttpClient("BOTCApp", y => { y.BaseAddress = new("https://botc.app/join/"); });
            x.AddHttpClient("BOTCContent", y => { y.BaseAddress = new("https://release.botc.app/resources/"); });
        });
        Client = builder.Build();
        Cache = (MemoryCache)Client.ServiceProvider.GetRequiredService<IMemoryCache>();
        IHttpClientFactory factory = Client.ServiceProvider.GetRequiredService<IHttpClientFactory>();
        AppHTTP = factory.CreateClient("BOTCApp");
        ContentHTTP = factory.CreateClient("BOTCContent");
        await BOTCData.Initialize();
        DiscordActivity activity = new("Blood on The Clocktower", DiscordActivityType.Playing);
        int attempts = 0;
        while (!Client.AllShardsConnected)
        {
            attempts++;
            try
            {
                await Client.ConnectAsync(activity, DiscordUserStatus.Online);
                break;
            }
            catch (Exception exception)
            {
                Logger.LogError(exception, "Failed to connect to Discord, tried {arg0} times!", attempts);
            }
            if (attempts >= 10)
            {
                Logger.LogCritical("Failed to connect to Discord, tried {arg0} times!", attempts);
                await EndProgram(1);
                return;
            }
            await Task.Delay(10000);
        }
        Logger.LogInformation("deBOTCBot Started!");
        TimeSpan second = TimeSpan.FromSeconds(1);
        LoopTimer = new PeriodicTimer(second);
        bool skipWait = false;
        while (skipWait || await LoopTimer.WaitForNextTickAsync())
        {
            long timestamp = TimeProvider.System.GetTimestamp();
            await UpdateInfosLoop();
            await DeleteLoop();
            await BOTCLoggerProvider.Instance.WriteLogsAsync();
            TimeSpan elapsed = TimeProvider.System.GetElapsedTime(timestamp);
            skipWait = elapsed >= second;
            if (!skipWait)
            {
                continue;
            }
            Logger.LogWarning("Looping actions took too long! ({arg0}ms)", elapsed.TotalMilliseconds);
        }
    }
    private static async Task<string> GetToken()
    {
        string filePath = Directory.GetFiles(AppContext.BaseDirectory, "*.env").FirstOrDefault();
        if (filePath == null)
        {
            goto Failed;
        }
        string[] lines = await File.ReadAllLinesAsync(filePath);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }
            string[] parts = line.Split('=');
            if (parts.Length != 2 || parts[0].Trim() != "DISCORD_TOKEN")
            {
                continue;
            }
            return parts[1].Trim();
        }
        Failed:
        return Environment.GetEnvironmentVariable("DISCORD_TOKEN");
    }
    internal static async Task UpdateInfosLoop()
    {
        ulong[] serverIds = [.. Servers.Keys];
        for (int i = 0; i < serverIds.Length; i++)
        {
            ulong serverId = serverIds[i];
            if (!Servers.ContainsKey(serverId))
            {
                continue;
            }
            ServerInfo info = Servers[serverId];
            ulong[] messageIds = await DataStorage.GetServerGameMessageInfos(info.GuildId);
            for (int j = 0; j < messageIds.Length; j++)
            {
                ulong messageId = messageIds[j];
                GameInfoBuilder game = await info.GetGameInfoBuilder(messageId);
                if (game == null || !game.DoUpdate)
                {
                    continue;
                }
                if (game.Replies.Count > 0)
                {
                    DateTimeOffset now = DateTimeOffset.UtcNow;
                    for (int k = 0; k < game.Replies.Count; k++)
                    {
                        DiscordMessage message = game.Replies[k];
                        if (message.Timestamp.AddMinutes(15) >= now)
                        {
                            continue;
                        }
                        DeleteQueue.Enqueue(message);
                        game.Replies.RemoveAt(k);
                        k--;
                    }
                }
                game.Time--;
                if (game.Time > 0)
                {
                    continue;
                }
                game.Time = game.Interval;
                int pings = await game.UpdateGameInfo(info);
                info.Logger.LogInformation("Updated \"{arg0}\" game information, pinged {arg1} users ({arg2})", game.Game.sessionId, pings, game.Game);
            }
        }
    }
    internal static async Task DeleteLoop()
    {
        if (DeleteQueue.IsEmpty)
        {
            return;
        }
        while (DeleteQueue.TryDequeue(out DiscordMessage message))
        {
            try
            {
                await message.DeleteAsync();
            }
            catch (Exception exception)
            {
                if (message.Channel?.GuildId != null && Servers.TryGetValue(message.Channel.GuildId.Value, out ServerInfo info))
                {
                    info.Logger.LogError(exception, "Failed to delete message with ID {arg0}!", message.Id);
                    continue;
                }
                Logger.LogError(exception, "Failed to delete message with ID {arg0} in server with ID {arg1}!", message?.Id, message?.Channel?.GuildId);
            }
        }
    }
    internal static void CommandsAction(IServiceProvider serviceProvider, CommandsExtension extension)
    {
        try
        {
            IEnumerable<ulong> guildIds = extension.DebugGuildId == 0 ? [] : [extension.DebugGuildId];
            List<CommandBuilder> commands = CommandsFromContainer(typeof(BOTCCommands), guildIds);
            CommandBuilder helpCommand = new CommandBuilder().WithName("help").WithGuildIds(guildIds);
            for (int i = 0; i < commands.Count; i++)
            {
                IReadOnlyList<CommandBuilder> commandWithSubs = commands[i].Flatten();
                for (int j = 0; j < commandWithSubs.Count; j++)
                {
                    CommandBuilder command = commandWithSubs[j];
                    if (command.Name == null)
                    {
                        continue;
                    }
                    HelpAttribute helpAttribute = (HelpAttribute)command.Attributes.FirstOrDefault(x => x is HelpAttribute);
                    if (helpAttribute == null)
                    {
                        continue;
                    }
                    StringBuilder helpString = new(helpAttribute.HelpText ?? command.Description ?? "Idk tbh");
                    RequirePermissionsAttribute permsAttribute = (RequirePermissionsAttribute)command.Attributes.FirstOrDefault(x => x is RequirePermissionsAttribute);
                    if (permsAttribute != null)
                    {
                        helpString.Append(", **Required Permission");
                        if (permsAttribute.UserPermissions.Count() > 1)
                        {
                            helpString.Append('s');
                        }
                        helpString.Append(": ").Append(permsAttribute.UserPermissions.ToString("name")).Append("**");
                    }
                    helpCommand.Subcommands.Add(new CommandBuilder().WithName(command.FullName.Replace('.', '_')).WithDescription("Display details for the specified command").WithParent(helpCommand).WithGuildIds(guildIds).WithDelegate(delegate (SlashCommandContext context)
                    { return BOTCCommands.BasicResponseCommand(context, helpString.ToString()); }));
                }
            }
            extension.AddCommands(commands);
            extension.AddCommand(helpCommand);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to add commands!");
        }
    }
    internal static List<CommandBuilder> CommandsFromContainer(Type type, IEnumerable<ulong> debugGuildIds)
    {
        if (type.GetCustomAttribute<CommandAttribute>() != null)
        {
            return [CommandBuilder.From(type).WithGuildIds(debugGuildIds)];
        }
        List<CommandBuilder> builders = [];
        MethodInfo[] mainMethods = type.GetMethods();
        for (int i = 0; i < mainMethods.Length; i++)
        {
            MethodInfo method = mainMethods[i];
            if (method.GetCustomAttribute<CommandAttribute>() == null)
            {
                continue;
            }
            builders.Add(CommandBuilder.From(method).WithGuildIds(debugGuildIds));
        }
        Type[] nestedTypes = type.GetNestedTypes();
        for (int i = 0; i < nestedTypes.Length; i++)
        {
            Type nestedType = nestedTypes[i];
            if (nestedType.GetCustomAttribute<CommandAttribute>() == null)
            {
                builders.AddRange(CommandsFromContainer(nestedType, debugGuildIds));
                continue;
            }
            builders.Add(CommandBuilder.From(nestedType).WithGuildIds(debugGuildIds));
        }
        return builders;
    }
    internal static async Task InitializeServer(DiscordGuild guild)
    {
        try
        {
            if (Servers.ContainsKey(guild.Id))
            {
                return;
            }
            ServerInfo info = new(guild);
            Servers.TryAdd(guild.Id, info);
            await info.Initialize();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Unable to initialize server \"{arg0}\"!", guild.Name);
        }
    }
    internal static async Task Interaction(DiscordClient client, ComponentInteractionCreatedEventArgs args)
    {
        LogDebug("Raw Interaction ID: \"{arg0}\"", args.Id);
        if (!args.Id.StartsWith("deBOTC"))
        {
            return;
        }
        ServerInfo info = Servers[args.Guild.Id];
        string id = args.Id["deBOTC".Length..];
        info.Logger.LogInformation("Button pressed with ID \"{arg0}\"", id);
        string[] validTypes = ["Restore", "CharacterView", "ScriptView", "GameInfo", "EditScript", "EditCharacter", "CharacterBrowser"];
        string type = null;
        for (int i = 0; i < validTypes.Length; i++)
        {
            if (id.StartsWith(validTypes[i]))
            {
                type = validTypes[i];
                break;
            }
        }
        if (string.IsNullOrEmpty(type))
        {
            return;
        }
        bool modal = false;
        try
        {
            modal = type switch
            {
                "Restore" => await RestoreBuilder.Interaction(args, id[type.Length..]),
                "CharacterView" => await CharacterInfoBuilder.Interaction(args, id[type.Length..]),
                "ScriptView" => await ScriptInfoBuilder.Interaction(args, id[type.Length..]),
                "GameInfo" => await GameInfoBuilder.Interaction(args, id[type.Length..]),
                "EditScript" => await EditScriptBuilder.Interaction(args, id[type.Length..]),
                "EditCharacter" => await EditCharacterBuilder.Interaction(args, id[type.Length..]),
                "CharacterBrowser" => await CharacterBrowserBuilder.Interaction(args, id[type.Length..]),
                _ => false
            };
        }
        catch (Exception exception)
        {
            info.Logger.LogError(exception, "Something went wrong when user with ID \"{arg0}\" pressed the button with ID \"{arg1}\"!", args.User.Id, id);
        }
        if (modal || args.Interaction.ResponseState > DiscordInteractionResponseState.Unacknowledged)
        {
            return;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
    }
    internal static async Task ModalSubmission(DiscordClient client, ModalSubmittedEventArgs args)
    {
        LogDebug("Raw Modal Submission ID: \"{arg0}\"", args.Id);
        if (!args.Id.StartsWith("deBOTC"))
        {
            return;
        }
        ServerInfo info = Servers[args.Interaction.Guild.Id];
        string id = args.Id["deBOTC".Length..];
        info.Logger.LogInformation("Modal submitted with ID \"{arg0}\"", id);
        string[] validTypes = ["CharacterViewModal", "GameInfoModal", "EditScriptModal", "EditCharacterModal", "CharacterBrowserModal"];
        string type = null;
        for (int i = 0; i < validTypes.Length; i++)
        {
            if (!id.StartsWith(validTypes[i]))
            {
                continue;
            }
            type = validTypes[i];
            break;
        }
        if (string.IsNullOrEmpty(type))
        {
            return;
        }
        try
        {
            switch (type)
            {
                case "CharacterViewModal":
                {
                    await CharacterInfoBuilder.Modal(args, id[type.Length..]);
                    break;
                }
                case "GameInfoModal":
                {
                    await GameInfoBuilder.Modal(args, id[type.Length..]);
                    break;
                }
                case "EditScriptModal":
                {
                    await EditScriptBuilder.Modal(args, id[type.Length..]);
                    break;
                }
                case "EditCharacterModal":
                {
                    await EditCharacterBuilder.Modal(args, id[type.Length..]);
                    break;
                }
                case "CharacterBrowserModal":
                {
                    await CharacterBrowserBuilder.Modal(args, id[type.Length..]);
                    break;
                }
                default:
                {
                    info.Logger.LogError("Modal with ID \"{arg0}\" was invalid!", id);
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            info.Logger.LogError(exception, "Something went wrong when user with ID \"{arg0}\" submitted modal with ID \"{arg1}\"!", args.Interaction.User.Id, id);
        }
        if (args.Interaction.ResponseState > DiscordInteractionResponseState.Unacknowledged)
        {
            return;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
    }
    internal static async Task MessageDeleted(DiscordClient client, MessageDeletedEventArgs args)
    {
        if (args.Message.Author != client.CurrentUser)
        {
            return;
        }
        ServerInfo info = Servers[args.Guild.Id];
        ulong messageId = args.Message.Id;
        if (await info.RemoveGameInfoBuilder(messageId))
        {
            return;
        }
        if (await info.RemoveCharacterInfoBuilder(messageId))
        {
            return;
        }
        if (await info.RemoveScriptInfoBuilder(messageId))
        {
            return;
        }
        if (await info.RemoveGameInfoReply(messageId))
        {
            return;
        }
    }
    internal static async Task JoinedServer(DiscordClient client, GuildCreatedEventArgs args)
    {
        Logger.LogInformation("Joined server: \"{arg0}\"", args.Guild.Name);
        await InitializeServer(args.Guild);
    }
    internal static async Task LeftServer(DiscordClient client, GuildDeletedEventArgs args)
    {
        Logger.LogInformation("Left server: \"{arg0}\"", args.Guild.Name);
        if (!Servers.TryRemove(args.Guild.Id, out ServerInfo info))
        {
            return;
        }
        await info.RemoveData();
    }
    internal static async Task ServerAvailable(DiscordClient client, GuildAvailableEventArgs args)
    {
        Logger.LogInformation("Server: \"{arg0}\" is available!", args.Guild.Name);
        await InitializeServer(args.Guild);
    }
    internal static async Task EndProgram(int exitCode, bool backup = false)
    {
        if (backup)
        {
            await DataStorage.CreateBackup();
        }
        await BOTCLoggerProvider.Instance.WriteLogsAsync();
        Environment.Exit(exitCode);
    }
    internal static void LogDebug(string message, params object[] args)
    {
        DeBUtils.LogDebug(Logger, message, args);
    }
    internal static async Task UnitTests()
    {
        try
        {
            ScriptFull[] scripts = await DataStorage.GetScripts();
            LogDebug("\nVanilla Scripts from database -");
            for (int i = 0; i < scripts.Length; i++)
            {
                ScriptFull script = scripts[i];
                LogDebug("\n\t{arg0} -\n\tName: {arg1}\n\tLogo: {arg2}\n\tAlmanac: {arg3}\n\tCharacters -\n", script.Script.Id, script.Script.Name, script.Script.Logo.AbsoluteUri, script.Script.Almanac.AbsoluteUri);
                for (int j = 0; j < script.VanillaCharacters.Count; j++)
                {
                    Character character = await DataStorage.GetCharacter(script.VanillaCharacters[j]);
                    LogDebug("\n\t\t{arg0} -\n\t\t\tName: {arg1}\n\t\t\tTeam: {arg2}\n\t\t\tAbility: {arg3}\n\t\t\tEdition: {arg4}\n\t\t\tFlavour: {arg5}\n\t\t\tFirstNightReminder: {arg6}\n\t\t\tOtherNightReminder: {arg7}\n\t\t\tSetup : {arg8}\n\t\t\tImages -\n\t\t\t\t{arg9}\n\t\t\tReminders -\n\t\t\t\t{arg10}\n\t\t\tGlobalReminders -\n\t\t\t\t{arg11}", character.Id, character.Name, character.Team, character.Ability, character.Edition, character.Flavour, character.FirstNightReminder, character.OtherNightReminder, character.Setup, character.Images.Select(x => x?.AbsoluteUri).NullableJoin("\n\t\t\t\t"), character.Reminders.NullableJoin("\n\t\t\t\t"), character.GlobalReminders.NullableJoin("\n\t\t\t\t"));
                    Jinx[] jinxes = character.Jinxes;
                    if (jinxes != null && jinxes.Length > 0)
                    {
                        LogDebug("\n\t\t\tJinxes -");
                        for (int k = 0; k < jinxes.Length; k++)
                        {
                            Jinx jinx = jinxes[k];
                            LogDebug("\t\t\t\t{arg0}: {arg1}", jinx.Id, jinx.Reason);
                        }
                    }
                    CharacterIntegration[] specials = character.Special;
                    if (specials != null && specials.Length > 0)
                    {
                        LogDebug("\n\t\t\tSpecials -");
                        for (int k = 0; k < specials.Length; k++)
                        {
                            CharacterIntegration special = specials[k];
                            LogDebug("\t\t\t\tType: {arg0}\n\t\t\t\tName: {arg1}\n\t\t\t\tValue: {arg2}\n\t\t\t\tTime: {arg3}\n\t\t\t\tGlobal: {arg4}\n", special.Type, special.Name, special.Value, special.Time, special.Global);
                        }
                    }
                }
                using FileStream file = new(script.Script.Id + ".json", FileMode.Create);
                using Stream memory = await BOTCData.WriteScriptJson(script);
                memory.Position = 0;
                await memory.CopyToAsync(file);
                await file.FlushAsync();
            }
            LogDebug("\nVanilla Scripts from JSON -");
            for (int i = 0; i < scripts.Length; i++)
            {
                FileStream file = new(scripts[i].Script.Id + ".json", FileMode.Open);
                ScriptFull script = await BOTCData.GetScriptJson(file);
                LogDebug("\n\t{arg0} -\n\tName: {arg1}\n\tLogo: {arg2}\n\tAlmanac: {arg3}\n\tCharacters -\n", script.Script.Id, script.Script.Name, script.Script.Logo.AbsoluteUri, script.Script.Almanac.AbsoluteUri);
                for (int j = 0; j < script.VanillaCharacters.Count; j++)
                {
                    Character character = await DataStorage.GetCharacter(script.VanillaCharacters[j]);
                    LogDebug("\n\t\t{arg0} -\n\t\t\tName: {arg1}\n\t\t\tTeam: {arg2}\n\t\t\tAbility: {arg3}\n\t\t\tEdition: {arg4}\n\t\t\tFlavour: {arg5}\n\t\t\tFirstNightReminder: {arg6}\n\t\t\tOtherNightReminder: {arg7}\n\t\t\tSetup : {arg8}\n\t\t\tImages -\n\t\t\t\t{arg9}\n\t\t\tReminders -\n\t\t\t\t{arg10}\n\t\t\tGlobalReminders -\n\t\t\t\t{arg11}", character.Id, character.Name, character.Team, character.Ability, character.Edition, character.Flavour, character.FirstNightReminder, character.OtherNightReminder, character.Setup, character.Images.Select(x => x?.AbsoluteUri).NullableJoin("\n\t\t\t\t"), character.Reminders.NullableJoin("\n\t\t\t\t"), character.GlobalReminders.NullableJoin("\n\t\t\t\t"));
                    Jinx[] jinxes = character.Jinxes;
                    if (jinxes != null && jinxes.Length > 0)
                    {
                        LogDebug("\n\t\t\tJinxes -");
                        for (int k = 0; k < jinxes.Length; k++)
                        {
                            Jinx jinx = jinxes[k];
                            LogDebug("\t\t\t\t{arg0}: {arg1}", jinx.Id, jinx.Reason);
                        }
                    }
                    CharacterIntegration[] specials = character.Special;
                    if (specials != null)
                    {
                        LogDebug("\n\t\t\tSpecials -");
                        for (int k = 0; k < specials.Length; k++)
                        {
                            CharacterIntegration special = specials[k];
                            LogDebug("\t\t\t\tType: {arg0}\n\t\t\t\tName: {arg1}\n\t\t\t\tValue: {arg2}\n\t\t\t\tTime: {arg3}\n\t\t\t\tGlobal: {arg4}\n", special.Type, special.Name, special.Value, special.Time, special.Global);
                        }
                    }
                }
            }
            FileInfo[] files = new DirectoryInfo(AppContext.BaseDirectory).CreateSubdirectory("test").GetFiles("*.json");
            LogDebug("\nCustom Scripts from JSON -");
            for (int i = 0; i < files.Length; i++)
            {
                FileStream file = new(files[i].FullName, FileMode.Open);
                ScriptFull script = await BOTCData.GetScriptJson(file);
                CustomScriptData scriptData = script.CustomScript;
                LogDebug("\n\t{arg0} -\n\tAuthor: {arg1}\n\tLogo: {arg2}\n\tHideTitle: {arg3}\n\tBackground: {arg4}\n\tAlmanac: {arg5}\n\tBootlegger -\n\t\t{arg6}\n\tFirstNight -\n\t\t{arg7}\n\tOtherNight -\n\t\t{arg8}\n\tVanilla Characters -\n\t\t{arg9}", scriptData.Name, scriptData.Author, scriptData.Logo?.AbsoluteUri, scriptData.HideTitle, scriptData.Background?.AbsoluteUri, scriptData.Almanac?.AbsoluteUri, scriptData.Bootlegger.NullableJoin("\n\t\t"), scriptData.FirstNight.NullableJoin("\n\t\t"), scriptData.OtherNight.NullableJoin("\n\t\t"), script.VanillaCharacters.NullableJoin("\n\t\t"));
                if (script.CustomCharacters != null)
                {
                    LogDebug("\n\tCustom Characters -");
                    for (int j = 0; j < script.CustomCharacters.Count; j++)
                    {
                        Character character = script.CustomCharacters[j];
                        if (character == null)
                        {
                            continue;
                        }
                        LogDebug("\n\t\t{arg0} -\n\t\t\tName: {arg1}\n\t\t\tTeam: {arg2}\n\t\t\tAbility: {arg3}\n\t\t\tEdition: {arg4}\n\t\t\tFlavour: {arg5}\n\t\t\tFirstNight: {arg6}\n\t\t\tFirstNightReminder: {arg7}\n\t\t\tOtherNight: {arg8}\n\t\t\tOtherNightReminder: {arg9}\n\t\t\tSetup: {arg10}\n\t\t\tImages -\n\t\t\t\t{arg11}\n\t\t\tReminders -\n\t\t\t\t{arg12}\n\t\t\tGlobalReminders -\n\t\t\t\t{arg13}", character.Id, character.Name, character.Team, character.Ability, character.Edition, character.Flavour, character.FirstNight, character.FirstNightReminder, character.OtherNight, character.OtherNightReminder, character.Setup, character.Images.Select(x => x?.AbsoluteUri).NullableJoin("\n\t\t\t\t"), character.Reminders.NullableJoin("\n\t\t\t\t"), character.GlobalReminders.NullableJoin("\n\t\t\t\t"));
                        Jinx[] jinxes = character.Jinxes;
                        if (jinxes != null && jinxes.Length > 0)
                        {
                            LogDebug("\n\t\t\tJinxes -");
                            for (int k = 0; k < jinxes.Length; k++)
                            {
                                Jinx jinx = jinxes[k];
                                LogDebug("\t\t\t\t{arg0}: {arg1}", jinx.Id, jinx.Reason);
                            }
                        }
                        CharacterIntegration[] specials = character.Special;
                        if (specials != null && specials.Length > 0)
                        {
                            LogDebug("\n\t\t\tSpecials -");
                            for (int k = 0; k < specials.Length; k++)
                            {
                                CharacterIntegration special = specials[k];
                                LogDebug("\t\t\t\tType: {arg0}\n\t\t\t\tName: {arg1}\n\t\t\t\tValue: {arg2}\n\t\t\t\tTime: {arg3}\n\t\t\t\tGlobal: {arg4}", special.Type, special.Name, special.Value, special.Time, special.Global);
                            }
                        }
                    }
                }
                await DataStorage.SetCustomScriptData(DebugId.Value, script);
            }
            ScriptFull[] customScripts = await DataStorage.GetCustomScripts(DebugId.Value);
            LogDebug("\nCustom Scripts from database -");
            for (int i = 0; i < customScripts.Length; i++)
            {
                ScriptFull script = customScripts[i];
                CustomScriptData scriptData = script.CustomScript;
                LogDebug("\n\t{arg0} -\n\tAuthor: {arg1}\n\tLogo: {arg2}\n\tHideTitle: {arg3}\n\tBackground: {arg4}\n\tAlmanac: {arg5}\n\tBootlegger -\n\t\t{arg6}\n\tFirstNight -\n\t\t{arg7}\n\tOtherNight -\n\t\t{arg8}\n\tVanilla Characters -\n\t\t{arg9}", scriptData.Name, scriptData.Author, scriptData.Logo?.AbsoluteUri, scriptData.HideTitle, scriptData.Background?.AbsoluteUri, scriptData.Almanac?.AbsoluteUri, scriptData.Bootlegger.NullableJoin("\n\t\t"), scriptData.FirstNight.NullableJoin("\n\t\t"), scriptData.OtherNight.NullableJoin("\n\t\t"), script.VanillaCharacters.NullableJoin("\n\t\t"));
                if (script.CustomCharacters == null)
                {
                    continue;
                }
                LogDebug("\n\tCustom Characters -");
                for (int j = 0; j < script.CustomCharacters.Count; j++)
                {
                    Character character = script.CustomCharacters[j];
                    if (character == null)
                    {
                        continue;
                    }
                    LogDebug("\n\t\t{arg0} -\n\t\t\tName: {arg1}\n\t\t\tTeam: {arg2}\n\t\t\tAbility: {arg3}\n\t\t\tEdition: {arg4}\n\t\t\tFlavour: {arg5}\n\t\t\tFirstNight: {arg6}\n\t\t\tFirstNightReminder: {arg7}\n\t\t\tOtherNight: {arg8}\n\t\t\tOtherNightReminder: {arg9}\n\t\t\tSetup: {arg10}\n\t\t\tImages -\n\t\t\t\t{arg11}\n\t\t\tReminders -\n\t\t\t\t{arg12}\n\t\t\tGlobalReminders -\n\t\t\t\t{arg13}", character.Id, character.Name, character.Team, character.Ability, character.Edition, character.Flavour, character.FirstNight, character.FirstNightReminder, character.OtherNight, character.OtherNightReminder, character.Setup, character.Images.Select(x => x?.AbsoluteUri).NullableJoin("\n\t\t\t\t"), character.Reminders.NullableJoin("\n\t\t\t\t"), character.GlobalReminders.NullableJoin("\n\t\t\t\t"));
                    Jinx[] jinxes = character.Jinxes;
                    if (jinxes != null && jinxes.Length > 0)
                    {
                        LogDebug("\n\t\t\tJinxes -");
                        for (int k = 0; k < jinxes.Length; k++)
                        {
                            Jinx jinx = jinxes[k];
                            LogDebug("\t\t\t\t{arg0}: {arg1}", jinx.Id, jinx.Reason);
                        }
                    }
                    CharacterIntegration[] specials = character.Special;
                    if (specials != null && specials.Length > 0)
                    {
                        LogDebug("\n\t\t\tSpecials -");
                        for (int k = 0; k < specials.Length; k++)
                        {
                            CharacterIntegration special = specials[k];
                            LogDebug("\t\t\t\tType: {arg0}\n\t\t\t\tName: {arg1}\n\t\t\t\tValue: {arg2}\n\t\t\t\tTime: {arg3}\n\t\t\t\tGlobal: {arg4}", special.Type, special.Name, special.Value, special.Time, special.Global);
                        }
                    }
                }
            }
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Test failed!");
        }
    }
}