using DeBOTCBot.Builders;
using DeBOTCBot.Serialization;
using DeBOTCBot.Utilities;
using DSharpPlus.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
namespace DeBOTCBot.Info;
internal class ServerInfo(DiscordGuild guild)
{
    internal ILogger Logger { get; } = BOTCLoggerProvider.Instance.CreateLogger(guild.Name);
    internal ulong GuildId { get; } = guild.Id;
    internal void LogDebug(string message, params object[] args)
    {
        DeBUtils.LogDebug(Logger, message, args);
    }
    internal async Task<DiscordGuild> GetServer()
    {
        if (DeBOTCBot.Cache.TryGetValue(GuildId, out DiscordGuild guild))
        {
            return guild;
        }
        return DeBOTCBot.Cache.Set(GuildId, await DeBOTCBot.Client.GetGuildAsync(GuildId), DeBUtils.NonEphemeralOptions);
    }
    internal async Task Initialize()
    {
        if (!await DataStorage.AddServerEntry(GuildId))
        {
            await DataStorage.CheckGameMessages(this, GuildId);
            await DataStorage.CheckCharacterMessages(this, GuildId);
            await DataStorage.CheckScriptMessages(this, GuildId);
        }
        if (GuildId == DeBOTCBot.DebugId)
        {
            await DeBOTCBot.UnitTests();
        }
        Logger.LogInformation("Data Initialized");
    }
    internal async Task RemoveData()
    {
        await DataStorage.RemoveServer(GuildId);
    }
    internal async Task<bool> AddCharacterInfoBuilder(ulong id, CharacterInfoBuilder builder, bool ephemeral)
    {
        if (ephemeral)
        {
            DeBOTCBot.Cache.Set(id, builder, DeBUtils.EphemeralOptions);
            return true;
        }
        DeBOTCBot.Cache.Set(id, builder, DeBUtils.NonEphemeralOptions);
        bool success = await DataStorage.AddServerCharacterMessageInfo(GuildId, id);
        return await DataStorage.SetCharacterMessageInfoData(builder) && success;
    }
    internal async Task<CharacterInfoBuilder> GetCharacterInfoBuilder(ulong id)
    {
        if (DeBOTCBot.Cache.TryGetValue(id, out CharacterInfoBuilder builder))
        {
            return builder;
        }
        return await DataStorage.GetCharacterMessageInfo(this, id);
    }
    internal async Task<bool> RemoveCharacterInfoBuilder(ulong id)
    {
        bool success = await DataStorage.RemoveCharacterMessageInfo(id);
        success &= await DataStorage.RemoveServerCharacterMessageInfo(GuildId, id);
        DeBOTCBot.Cache.Remove(id);
        return success;
    }
    internal async Task<bool> AddScriptInfoBuilder(ulong id, ScriptInfoBuilder builder, bool ephemeral)
    {
        if (ephemeral)
        {
            DeBOTCBot.Cache.Set(id, builder, DeBUtils.EphemeralOptions);
            return true;
        }
        DeBOTCBot.Cache.Set(id, builder, DeBUtils.NonEphemeralOptions);
        bool success = await DataStorage.AddServerScriptMessageInfo(GuildId, id);
        return await DataStorage.SetScriptMessageInfoData(builder) && success;
    }
    internal async Task<ScriptInfoBuilder> GetScriptInfoBuilder(ulong id)
    {
        if (DeBOTCBot.Cache.TryGetValue(id, out ScriptInfoBuilder builder))
        {
            return builder;
        }
        return await DataStorage.GetScriptMessageInfo(this, id);
    }
    internal async Task<bool> RemoveScriptInfoBuilder(ulong id)
    {
        bool success = await DataStorage.RemoveScriptMessageInfo(id);
        success &= await DataStorage.RemoveServerScriptMessageInfo(GuildId, id);
        DeBOTCBot.Cache.Remove(id);
        return success;
    }
    internal async Task<bool> AddGameInfoBuilder(ulong id, GameInfoBuilder builder, bool ephemeral)
    {
        if (ephemeral)
        {
            DeBOTCBot.Cache.Set(id, builder, DeBUtils.EphemeralOptions);
            return true;
        }
        DeBOTCBot.Cache.Set(id, builder, DeBUtils.NonEphemeralOptions);
        bool success = true;
        if (!string.IsNullOrWhiteSpace(builder.Game.sessionId))
        {
            success &= await DataStorage.AddServerSession(GuildId, builder.Game.sessionId);
        }
        success &= await DataStorage.AddServerGameMessageInfo(GuildId, id);
        success &= await DataStorage.SetGameMessageInfoData(GuildId, builder);
        return success;
    }
    internal async Task<GameInfoBuilder> GetGameInfoBuilder(ulong id)
    {
        if (DeBOTCBot.Cache.TryGetValue(id, out GameInfoBuilder builder))
        {
            return builder;
        }
        return await DataStorage.GetGameMessageInfo(this, id);
    }
    internal async Task<bool> RemoveGameInfoBuilder(ulong id)
    {
        bool success = await DataStorage.RemoveGameMessageInfo(id);
        success &= await DataStorage.RemoveServerGameMessageInfo(GuildId, id);
        DeBOTCBot.Cache.Remove(id);
        return success;
    }
    internal async Task<bool> RemoveGameInfoReply(ulong id)
    {
        ulong gameInfoId = await DataStorage.RemoveAnyGameMessageInfoReply(id);
        if (gameInfoId == 0)
        {
            return false;
        }
        GameInfoBuilder builder = await GetGameInfoBuilder(gameInfoId);
        if (builder == null)
        {
            return false;
        }
        return builder.Replies.RemoveAll(x => x.Id == id) > 0;
    }
}