using DeBOTCBot.Builders;
using DeBOTCBot.Game;
using DeBOTCBot.Info;
using DeBOTCBot.Utilities;
using DSharpPlus.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Data.Common;
using System.Text;
namespace DeBOTCBot.Serialization;
internal static class DataStorage
{
    private const string SQLSource = "debotcdata";
    private static int backupLimit = 5;
    internal static int BackupLimit
    {
        get
        {
            return backupLimit;
        }
        set
        {
            backupLimit = Math.Max(1, value);
        }
    }
    private static SqliteConnection Connection { get; set; }
    private static PeriodicTimer BackupTimer { get; set; }
    internal static async Task<bool> Initialize()
    {
        bool success = false;
        try
        {
            await StartConnection();
            success = await GenerateTables();
            BackupTimer = new PeriodicTimer(TimeSpan.FromDays(1));
            _ = Task.Run(BackupLoop);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong while initializing the SQL connection!");
        }
        return success;
    }
    internal static async Task StartConnection()
    {
        if (Connection == null)
        {
            SqliteConnectionStringBuilder connectionString = new() { DataSource = $"{SQLSource}.db", Mode = SqliteOpenMode.ReadWriteCreate };
            Connection = new(connectionString.ToString());
        }
        await Connection.OpenAsync();
    }
    internal static async Task BackupLoop()
    {
        while (await BackupTimer.WaitForNextTickAsync())
        {
            try
            {
                await CreateBackup();
            }
            catch (Exception exception)
            {
                DeBOTCBot.Logger.LogError(exception, "Something went wrong while attempting to back up the database!");
            }
        }
    }
    internal static async Task<bool> GenerateTables()
    {
        bool success = false;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "CREATE TABLE IF NOT EXISTS Servers(ServerId TEXT PRIMARY KEY, KnownSessions TEXT, ExistingCharacterInfos TEXT, ExistingScriptInfos TEXT, ExistingGameInfos TEXT)";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS CharacterInfos(ServerId TEXT, MessageId TEXT UNIQUE, ChannelId TEXT, Character TEXT, PRIMARY KEY (ServerId, MessageId))";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS ScriptInfos(ServerId TEXT, MessageId TEXT UNIQUE, ChannelId TEXT, Script TEXT, PRIMARY KEY (ServerId, MessageId))";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS GameInfos(ServerId TEXT, MessageId TEXT UNIQUE, ChannelId TEXT, Session TEXT, Interval INTEGER, ToDelete TEXT, PRIMARY KEY (ServerId, MessageId))";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS Characters(ServerId TEXT, Id TEXT, Name TEXT, Team TEXT, Ability TEXT, Edition TEXT, Images TEXT, Flavour TEXT, FirstNight INTEGER, FirstNightReminder TEXT, OtherNight INTEGER, OtherNightReminder TEXT, RemindersLocal TEXT, RemindersGlobal TEXT, Setup INTEGER, Jinxes TEXT, Integrations TEXT, PRIMARY KEY (ServerId, Id))";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS Scripts(ServerId TEXT, Name TEXT, Author TEXT, Logo TEXT, HideTitle INTEGER, Background TEXT, Almanac TEXT, Bootlegger TEXT, FirstNight TEXT, OtherNight TEXT, Characters TEXT, PRIMARY KEY (ServerId, Name, Author))";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS VanillaCharacters(Id TEXT PRIMARY KEY, Name TEXT, Team TEXT, Ability TEXT, Edition TEXT, Images TEXT, Flavour TEXT, FirstNightReminder TEXT, OtherNightReminder TEXT, RemindersLocal TEXT, RemindersGlobal TEXT, Setup INTEGER, Jinxes TEXT, Integrations TEXT)";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS VanillaScripts(Id TEXT PRIMARY KEY, Name TEXT, Logo TEXT, Almanac TEXT, Characters TEXT)";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS FirstOrder(OrderIndex INTEGER PRIMARY KEY, Id TEXT)";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "CREATE TABLE IF NOT EXISTS OtherOrder(OrderIndex INTEGER PRIMARY KEY, Id TEXT)";
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
            success = true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong while generating SQL tables!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    internal static async Task<Character> GetCharacter(string id)
    {
        id ??= string.Empty;
        if (DeBOTCBot.Cache.TryGetValue(id, out Character character))
        {
            if (character == null)
            {
                DeBOTCBot.Cache.Remove(id);
            }
            else
            {
                return character;
            }
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id ?? string.Empty);
            command.CommandText = "SELECT Name, Team, Ability, Edition, Images, Flavour, FirstNightReminder, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM VanillaCharacters WHERE Id = $id LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return default;
            }
            return DeBOTCBot.Cache.Set<Character>(id, new(id, reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4).Split('\t'), reader.GetString(5), await GetFirstOrderOf(id), reader.GetString(6), await GetOtherOrderOf(id), reader.GetString(7), reader.GetString(8).Split('\t'), reader.GetString(9).Split('\t'), reader.GetBoolean(10), reader.GetString(11).Split('\t'), reader.GetString(12).Split('\t')), DeBUtils.NonEphemeralOptions);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return default;
    }
    internal static async Task<Character> GetCharacterFromName(string nameOrId)
    {
        nameOrId ??= string.Empty;
        if (DeBOTCBot.Cache.TryGetValue(nameOrId, out Character character))
        {
            if (character == null)
            {
                DeBOTCBot.Cache.Remove(nameOrId);
            }
            else
            {
                return character;
            }
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$nameOrId", nameOrId ?? string.Empty);
            command.CommandText = "SELECT Id, Name, Team, Ability, Edition, Images, Flavour, FirstNightReminder, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM VanillaCharacters WHERE Id = $nameOrId OR Name LIKE $nameOrId LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return default;
            }
            string id = reader.GetString(0);
            return DeBOTCBot.Cache.Set<Character>(id, new(id, reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5).Split('\t'), reader.GetString(6), await GetFirstOrderOf(id), reader.GetString(7), await GetOtherOrderOf(id), reader.GetString(8), reader.GetString(9).Split('\t'), reader.GetString(10).Split('\t'), reader.GetBoolean(11), reader.GetString(12).Split('\t'), reader.GetString(13).Split('\t')), DeBUtils.NonEphemeralOptions);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return default;
    }
    internal static async Task<string> GetCharacterName(string id)
    {
        id ??= string.Empty;
        if (DeBOTCBot.Cache.TryGetValue(id, out Character character))
        {
            if (character == null)
            {
                DeBOTCBot.Cache.Remove(id);
            }
            else
            {
                return character.Name;
            }
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id ?? string.Empty);
            command.CommandText = "SELECT Name FROM VanillaCharacters WHERE Id = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                return value.ToString();
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return string.Empty;
    }
    private static async Task<bool> SetCharacterData(string id, string name, string team, string ability, string edition, string images, string flavour, string firstNightReminder, string otherNightReminder, string remindersLocal, string remindersGlobal, int setup, string jinxes, string specials)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.Parameters.AddWithValue("$ability", ability ?? string.Empty);
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$images", images ?? string.Empty);
            command.Parameters.AddWithValue("$flavour", flavour ?? string.Empty);
            command.Parameters.AddWithValue("$first", firstNightReminder ?? string.Empty);
            command.Parameters.AddWithValue("$other", otherNightReminder ?? string.Empty);
            command.Parameters.AddWithValue("$local", remindersLocal ?? string.Empty);
            command.Parameters.AddWithValue("$global", remindersGlobal ?? string.Empty);
            command.Parameters.AddWithValue("$setup", setup);
            command.Parameters.AddWithValue("$jinxes", jinxes ?? string.Empty);
            command.Parameters.AddWithValue("$specials", specials ?? string.Empty);
            command.CommandText = "INSERT INTO VanillaCharacters VALUES($id, $name, $team, $ability, $edition, $images, $flavour, $first, $other, $local, $global, $setup, $jinxes, $specials) ON CONFLICT DO UPDATE SET Name = $name, Team = $team, Ability = $ability, Edition = $edition, Images = $images, Flavour = $flavour, FirstNightReminder = $first, OtherNightReminder = $other, RemindersLocal = $local, RemindersGlobal = $global, Setup = $setup, Jinxes = $jinxes, Integrations = $specials";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCharacterData(string id, string name, Team team, string ability, string edition, IEnumerable<Uri> images, string flavour, string firstNightReminder, string otherNightReminder, IEnumerable<string> remindersLocal, IEnumerable<string> remindersGlobal, bool setup, IEnumerable<Jinx> jinxes, IEnumerable<CharacterIntegration> specials)
    {
        return await SetCharacterData(id, name, team.ToString().ToLower(), ability, edition, images.Select(x => x?.AbsoluteUri).NullableJoin('\t'), flavour, firstNightReminder, otherNightReminder, remindersLocal.NullableJoin('\t'), remindersGlobal.NullableJoin('\t'), Convert.ToInt32(setup), jinxes.NullableJoin('\t'), specials.NullableJoin('\t'));
    }
    internal static async Task<bool> SetCharacterData(Character character)
    {
        return await SetCharacterData(character.Id, character.Name, character.Team, character.Ability, character.Edition, character.Images, character.Flavour, character.FirstNightReminder, character.OtherNightReminder, character.Reminders, character.GlobalReminders, character.Setup, character.Jinxes, character.Special);
    }
    internal static async Task<bool> PropogateJinxes()
    {
        bool success = false;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "SELECT Id, Jinxes FROM VanillaCharacters";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            Dictionary<string, List<Jinx>> jinxes = [];
            while (await reader.ReadAsync())
            {
                string id = reader.GetString(0);
                string[] jinxStrings = reader.GetString(1).Split('\t');
                List<Jinx> first = null;
                for (int i = 0; i < jinxStrings.Length; i++)
                {
                    if (!Jinx.TryParse(jinxStrings[i], out Jinx firstJinx))
                    {
                        continue;
                    }
                    if (first == null && !jinxes.TryGetValue(id, out first))
                    {
                        first = [];
                        jinxes.Add(id, first);
                    }
                    first.Add(firstJinx);
                    if (!jinxes.TryGetValue(firstJinx.Id, out List<Jinx> second))
                    {
                        second = [];
                        jinxes.Add(firstJinx.Id, second);
                    }
                    second.Add(new(id, firstJinx.Reason));
                }
                if (first == null || first.Count == 0)
                {
                    jinxes.Remove(id);
                }
            }
            await reader.CloseAsync();
            KeyValuePair<string, List<Jinx>>[] array = [..jinxes];
            foreach (KeyValuePair<string, List<Jinx>> pair in array)
            {
                jinxes[pair.Key] = [..pair.Value.Distinct()];
            }
            string[] jinxedIds = [..jinxes.Keys];
            command.Parameters.Add("$id", SqliteType.Text);
            command.Parameters.Add("$jinxes", SqliteType.Text);
            command.CommandText = "UPDATE OR IGNORE VanillaCharacters SET Jinxes = $jinxes WHERE Id = $id";
            for (int i = 0; i < jinxedIds.Length; i++)
            {
                string jinxedId = jinxedIds[i];
                command.Parameters["$id"].Value = jinxedId;
                command.Parameters["$jinxes"].Value = string.Join('\t', jinxes[jinxedId]);
                await command.ExecuteNonQueryAsync();
            }
            await transaction.CommitAsync();
            success = true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<string[]> GetCharacterIds(string team, string edition)
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Id FROM VanillaCharacters WHERE (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> ids = [];
            while (await reader.ReadAsync())
            {
                ids.Add(reader.GetString(0));
            }
            result = [.. ids];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string[]> GetCharacterIds(Team? team = null, string edition = null)
    {
        return await GetCharacterIds(team?.ToString().ToLower(), edition);
    }
    private static async Task<string[]> GetCharacterNames(string team, string edition)
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Name FROM VanillaCharacters WHERE (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> ids = [];
            while (await reader.ReadAsync())
            {
                ids.Add(reader.GetString(0));
            }
            result = [.. ids];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string[]> GetCharacterNames(Team? team = null, string edition = null)
    {
        return await GetCharacterNames(team?.ToString().ToLower(), edition);
    }
    private static async Task<Character[]> GetCharacters(string team, string edition)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "SELECT Id, Name, Team, Ability, Edition, Images, Flavour, FirstNightReminder, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM VanillaCharacters WHERE ($edition = $empty OR Edition = $edition) AND ($team = $empty OR Team = $team) ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<Character> characters = [];
            while (await reader.ReadAsync())
            {
                string characterId = reader.GetString(0);
                if (DeBOTCBot.Cache.TryGetValue(characterId, out Character character))
                {
                    characters.Add(character);
                    continue;
                }
                characters.Add(DeBOTCBot.Cache.Set<Character>(characterId, new(characterId, reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5).Split('\t'), reader.GetString(6), await GetFirstOrderOf(characterId), reader.GetString(7), await GetOtherOrderOf(characterId), reader.GetString(8), reader.GetString(9).Split('\t'), reader.GetString(10).Split('\t'), reader.GetBoolean(11), reader.GetString(12).Split('\t'), reader.GetString(13).Split('\t')), DeBUtils.NonEphemeralOptions));
            }
            return [..characters];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return [];
    }
    internal static async Task<Character[]> GetCharacters(Team? team = null, string edition = null)
    {
        return await GetCharacters(team?.ToString().ToLower(), edition);
    }
    internal static async Task<string[]> GetEditions()
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "SELECT DISTINCT Edition FROM VanillaCharacters ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> editions = [];
            while (await reader.ReadAsync())
            {
                editions.Add(reader.GetString(0));
            }
            result = [..editions];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    private static async Task<Character> GetCustomCharacter(string id, string characterId)
    {
        characterId ??= string.Empty;
        string cacheId = string.Join('\t', id, characterId);
        if (DeBOTCBot.Cache.TryGetValue(cacheId, out Character character))
        {
            if (character == null)
            {
                DeBOTCBot.Cache.Remove(cacheId);
            }
            else
            {
                return character;
            }
        }
        try
        {
            if (BOTCData.CharacterIds.Contains(characterId))
            {
                return null;
            }
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$serverId", id);
            command.Parameters.AddWithValue("$id", characterId ?? string.Empty);
            command.CommandText = "SELECT Name, Team, Ability, Images, Flavour, FirstNight, FirstNightReminder, OtherNight, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM Characters WHERE Id = $id AND ServerId = $serverId LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }
            return DeBOTCBot.Cache.Set<Character>(cacheId, new(characterId, reader.GetString(0), reader.GetString(1), reader.GetString(2), "custom", reader.GetString(3).Split('\t'), reader.GetString(4), reader.GetInt32(5), reader.GetString(6), reader.GetInt32(7), reader.GetString(8), reader.GetString(9).Split('\t'), reader.GetString(10).Split('\t'), reader.GetBoolean(11), reader.GetString(12).Split('\t'), reader.GetString(13).Split('\t')), DeBUtils.NonEphemeralOptions);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return null;
    }
    internal static async Task<Character> GetCustomCharacter(ulong id, string characterId)
    {
        return await GetCustomCharacter(id.ToString(), characterId);
    }
    private static async Task<Character> GetCustomCharacterFromName(string id, string nameOrId)
    {
        nameOrId ??= string.Empty;
        string cacheId = string.Join('\t', id, nameOrId);
        if (DeBOTCBot.Cache.TryGetValue(cacheId, out Character character))
        {
            if (character != null)
            {
                return character;
            }
            DeBOTCBot.Cache.Remove(cacheId);
        }
        try
        {
            if (BOTCData.CharacterIds.Contains(nameOrId))
            {
                return default;
            }
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$nameOrId", nameOrId);
            command.CommandText = "SELECT Id, Name, Team, Ability, Images, Flavour, FirstNight, FirstNightReminder, OtherNight, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM Characters WHERE (Id = $nameOrId OR Name LIKE $nameOrId) AND ServerId = $id LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return default;
            }
            return DeBOTCBot.Cache.Set<Character>(string.Join('\t', id, reader.GetString(0)), new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), "custom", reader.GetString(4).Split('\t'), reader.GetString(5), reader.GetInt32(6), reader.GetString(7), reader.GetInt32(8), reader.GetString(9), reader.GetString(10).Split('\t'), reader.GetString(11).Split('\t'), reader.GetBoolean(12), reader.GetString(13).Split('\t'), reader.GetString(14).Split('\t')), DeBUtils.NonEphemeralOptions);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return default;
    }
    internal static async Task<Character> GetCustomCharacterFromName(ulong id, string nameOrId)
    {
        return await GetCustomCharacterFromName(id.ToString(), nameOrId);
    }
    internal static async Task<Character> GetAnyCharacter(string characterId, ulong? id = null)
    {
        if (id == null || BOTCData.CharacterIds.Contains(characterId))
        {
            return await GetCharacter(characterId);
        }
        return await GetCustomCharacter(id.Value, characterId);
    }
    internal static async Task<Character> GetAnyCharacterFromName(string nameOrId, ulong? id = null)
    {
        if (id == null || BOTCData.CharacterIds.Contains(nameOrId) || BOTCData.Characters.Contains(nameOrId))
        {
            return await GetCharacterFromName(nameOrId);
        }
        return await GetCustomCharacterFromName(id.Value, nameOrId);
    }
    internal static async Task<string> GetAnyCharacterName(string characterId, ulong? id = null)
    {
        if (id == null || BOTCData.CharacterIds.Contains(characterId))
        {
            return await GetCharacterName(characterId);
        }
        return await GetCustomCharacterName(id.Value, characterId);
    }
    private static async Task<Character[]> GetAnyCharacters(string id, string team, string edition)
    {
        SqliteDataReader reader = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Id, Name, Team, Ability, Edition, Images, Flavour, FirstNightReminder, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM VanillaCharacters WHERE (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            reader = await command.ExecuteReaderAsync();
            List<Character> characters = [];
            while (await reader.ReadAsync())
            {
                string characterId = reader.GetString(0);
                if (DeBOTCBot.Cache.TryGetValue(characterId, out Character character))
                {
                    characters.Add(character);
                    continue;
                }
                characters.Add(DeBOTCBot.Cache.Set<Character>(characterId, new(characterId, reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5).Split('\t'), reader.GetString(6), await GetFirstOrderOf(characterId), reader.GetString(7), await GetOtherOrderOf(characterId), reader.GetString(8), reader.GetString(9).Split('\t'), reader.GetString(10).Split('\t'), reader.GetBoolean(11), reader.GetString(12).Split('\t'), reader.GetString(13).Split('\t')), DeBUtils.NonEphemeralOptions));
            }
            await reader.CloseAsync();
            if (string.IsNullOrEmpty(id))
            {
                return [..characters];
            }
            command.Parameters.RemoveAt(0);
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Id, Name, Team, Ability, Images, Flavour, FirstNight, FirstNightReminder, OtherNight, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM Characters WHERE ServerId = $id AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string characterId = reader.GetString(0);
                string cacheId = string.Join('\t', id, characterId);
                if (DeBOTCBot.Cache.TryGetValue(cacheId, out Character character) && character != null)
                {
                    characters.Add(character);
                    continue;
                }
                characters.Add(DeBOTCBot.Cache.Set<Character>(cacheId, new(characterId, reader.GetString(1), reader.GetString(2), reader.GetString(3), "custom", reader.GetString(4).Split('\t'), reader.GetString(5), reader.GetInt32(6), reader.GetString(7), reader.GetInt32(8), reader.GetString(9), reader.GetString(10).Split('\t'), reader.GetString(11).Split('\t'), reader.GetBoolean(12), reader.GetString(13).Split('\t'), reader.GetString(14).Split('\t')), DeBUtils.NonEphemeralOptions));
            }
            return [..characters];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
            {
                await reader.CloseAsync();
            }
        }
        return [];
    }
    internal static async Task<Character[]> GetAnyCharacters(ulong? id = null, Team? team = null, string edition = null)
    {
        return await GetAnyCharacters(id?.ToString(), team?.ToString().ToLower(), edition);
    }
    private static async Task<string[]> GetAnyCharacterNames(string id, string team, string edition)
    {
        SqliteDataReader reader = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Name FROM VanillaCharacters WHERE (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            reader = await command.ExecuteReaderAsync();
            List<string> characters = [];
            while (await reader.ReadAsync())
            {
                characters.Add(reader.GetString(0));
            }
            await reader.CloseAsync();
            if (string.IsNullOrEmpty(id))
            {
                return [..characters];
            }
            command.Parameters.RemoveAt(0);
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Name FROM Characters WHERE ServerId = $id AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                characters.Add(reader.GetString(0));
            }
            return [..characters];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
            {
                await reader.CloseAsync();
            }
        }
        return [];
    }
    internal static async Task<string[]> GetAnyCharacterNames(ulong? id = null, Team? team = null, string edition = null)
    {
        return await GetAnyCharacterNames(id?.ToString(), team?.ToString().ToLower(), edition);
    }
    private static async Task<string[]> GetAnyCharacterIds(string id, string team, string edition)
    {
        SqliteDataReader reader = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Id FROM VanillaCharacters WHERE (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            reader = await command.ExecuteReaderAsync();
            List<string> characters = [];
            while (await reader.ReadAsync())
            {
                characters.Add(reader.GetString(0));
            }
            await reader.CloseAsync();
            if (string.IsNullOrEmpty(id))
            {
                return [..characters];
            }
            command.Parameters.RemoveAt(0);
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Id FROM Characters WHERE ServerId = $id AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                characters.Add(reader.GetString(0));
            }
            return [..characters];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
            {
                await reader.CloseAsync();
            }
        }
        return [];
    }
    internal static async Task<string[]> GetAnyCharacterIds(ulong? id = null, Team? team = null, string edition = null)
    {
        return await GetAnyCharacterIds(id?.ToString(), team?.ToString().ToLower(), edition);
    }
    private static async Task<string> GetCustomCharacterName(string id, string characterId)
    {
        characterId ??= string.Empty;
        string cacheId = string.Join('\t', id, characterId);
        if (DeBOTCBot.Cache.TryGetValue(cacheId, out Character character))
        {
            if (character == null)
            {
                DeBOTCBot.Cache.Remove(cacheId);
            }
            else
            {
                return character.Name;
            }
        }
        try
        {
            if (BOTCData.CharacterIds.Contains(characterId))
            {
                return string.Empty;
            }
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$serverId", id);
            command.Parameters.AddWithValue("$id", characterId ?? string.Empty);
            command.CommandText = "SELECT Name FROM Characters WHERE Id = $id AND ServerId = $serverId LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                return value.ToString();
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return string.Empty;
    }
    internal static async Task<string> GetCustomCharacterName(ulong id, string characterId)
    {
        return await GetCustomCharacterName(id.ToString(), characterId);
    }
    private static async Task<bool> SetCustomCharacterId(string id, string oldCharacterId, string newCharacterId)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$oldId", oldCharacterId ?? string.Empty);
            command.Parameters.AddWithValue("$newId", newCharacterId ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Id = $newId WHERE ServerId = $id AND Id = $oldId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterId(ulong id, string oldCharacterId, string newCharacterId)
    {
        return await SetCustomCharacterId(id.ToString(), oldCharacterId, newCharacterId);
    }
    private static async Task<bool> SetCustomCharacterName(string id, string characterId, string newName)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newName", newName ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Name = $newName WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterName(ulong id, string characterId, string newName)
    {
        return await SetCustomCharacterName(id.ToString(), characterId, newName);
    }
    private static async Task<bool> SetCustomCharacterTeam(string id, string characterId, string newTeam)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newTeam", newTeam ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Team = $newTeam WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterTeam(ulong id, string characterId, Team newTeam)
    {
        return await SetCustomCharacterTeam(id.ToString(), characterId, newTeam.ToString().ToLower());
    }
    private static async Task<bool> SetCustomCharacterAbility(string id, string characterId, string newAbility)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newAbility", newAbility ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Ability = $newAbility WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterAbility(ulong id, string characterId, string newAbility)
    {
        return await SetCustomCharacterAbility(id.ToString(), characterId, newAbility);
    }
    private static async Task<bool> SetCustomCharacterImages(string id, string characterId, string newImages)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newImages", newImages ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Images = $newImages WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterImages(ulong id, string characterId, IEnumerable<Uri> newImages)
    {
        return await SetCustomCharacterImages(id.ToString(), characterId, newImages?.Select(x => x.AbsoluteUri).NullableJoin('\t'));
    }
    private static async Task<bool> SetCustomCharacterFlavour(string id, string characterId, string newFlavour)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newFlavour", newFlavour ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Flavour = $newFlavour WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterFlavour(ulong id, string characterId, string newFlavour)
    {
        return await SetCustomCharacterFlavour(id.ToString(), characterId, newFlavour);
    }
    private static async Task<bool> SetCustomCharacterFirstNight(string id, string characterId, int newFirstNight)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newFirstNight", newFirstNight);
            command.CommandText = "UPDATE Characters SET FirstNight = $newFirstNight WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterFirstNight(ulong id, string characterId, int newFirstNight)
    {
        return await SetCustomCharacterFirstNight(id.ToString(), characterId, newFirstNight);
    }
    private static async Task<bool> SetCustomCharacterFirstNightReminder(string id, string characterId, string newFirstNightReminder)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newFirstNightReminder", newFirstNightReminder);
            command.CommandText = "UPDATE Characters SET FirstNightReminder = $newFirstNightReminder WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterFirstNightReminder(ulong id, string characterId, string newFirstNightReminder)
    {
        return await SetCustomCharacterFirstNightReminder(id.ToString(), characterId, newFirstNightReminder);
    }
    private static async Task<bool> SetCustomCharacterOtherNight(string id, string characterId, int newOtherNight)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newOtherNight", newOtherNight);
            command.CommandText = "UPDATE Characters SET OtherNight = $newOtherNight WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterOtherNight(ulong id, string characterId, int newOtherNight)
    {
        return await SetCustomCharacterOtherNight(id.ToString(), characterId, newOtherNight);
    }
    private static async Task<bool> SetCustomCharacterOtherNightReminder(string id, string characterId, string newOtherNightReminder)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newOtherNightReminder", newOtherNightReminder);
            command.CommandText = "UPDATE Characters SET OtherNightReminder = $newFirstNightReminder WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterOtherNightReminder(ulong id, string characterId, string newOtherNightReminder)
    {
        return await SetCustomCharacterOtherNightReminder(id.ToString(), characterId, newOtherNightReminder);
    }
    private static async Task<bool> SetCustomCharacterLocalReminders(string id, string characterId, string newLocalReminders)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newLocalReminders", newLocalReminders ?? string.Empty);
            command.CommandText = "UPDATE Characters SET RemindersLocal = $newLocalReminders WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterLocalReminders(ulong id, string characterId, IEnumerable<string> newLocalReminders)
    {
        return await SetCustomCharacterLocalReminders(id.ToString(), characterId, newLocalReminders.NullableJoin('\t'));
    }
    private static async Task<bool> SetCustomCharacterGlobalReminders(string id, string characterId, string newGlobalReminders)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newGlobalReminders", newGlobalReminders ?? string.Empty);
            command.CommandText = "UPDATE Characters SET RemindersGlobal = $newGlobalReminders WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterGlobalReminders(ulong id, string characterId, IEnumerable<string> newGlobalReminders)
    {
        return await SetCustomCharacterGlobalReminders(id.ToString(), characterId, newGlobalReminders.NullableJoin('\t'));
    }
    private static async Task<bool> SetCustomCharacterSetup(string id, string characterId, int newSetup)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newSetup", newSetup);
            command.CommandText = "UPDATE Characters SET Setup = $newSetup WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterSetup(ulong id, string characterId, bool newSetup)
    {
        return await SetCustomCharacterSetup(id.ToString(), characterId, Convert.ToInt32(newSetup));
    }
    private static async Task<bool> SetCustomCharacterJinxes(string id, string characterId, string newJinxes)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newJinxes", newJinxes ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Jinxes = $newJinxes WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterJinxes(ulong id, string characterId, IEnumerable<Jinx> newJinxes)
    {
        return await SetCustomCharacterJinxes(id.ToString(), characterId, newJinxes.NullableJoin('\t'));
    }
    private static async Task<bool> SetCustomCharacterIntegrations(string id, string characterId, string newIntegrations)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$newIntegrations", newIntegrations ?? string.Empty);
            command.CommandText = "UPDATE Characters SET Integrations = $newIntegrations WHERE ServerId = $id AND Id = $characterId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterIntegrations(ulong id, string characterId, IEnumerable<CharacterIntegration> newIntegrations)
    {
        return await SetCustomCharacterIntegrations(id.ToString(), characterId, newIntegrations.NullableJoin('\t'));
    }
    private static async Task<bool> SetCustomCharacterData(string id, string characterId, string name, string team, string abilityText, string imageUrls, string flavourText, int firstWake, string firstReminder, int otherWake, string otherReminder, string localReminders, string globalReminders, int setup, string jinxes, string integrations)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$serverId", id);
            command.Parameters.AddWithValue("$id", characterId ?? string.Empty);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.Parameters.AddWithValue("$ability", abilityText ?? string.Empty);
            command.Parameters.AddWithValue("$images", imageUrls ?? string.Empty);
            command.Parameters.AddWithValue("$flavour", flavourText ?? string.Empty);
            command.Parameters.AddWithValue("$firstWake", firstWake);
            command.Parameters.AddWithValue("$firstRemind", firstReminder ?? string.Empty);
            command.Parameters.AddWithValue("$otherWake", otherWake);
            command.Parameters.AddWithValue("$otherRemind", otherReminder ?? string.Empty);
            command.Parameters.AddWithValue("$local", localReminders ?? string.Empty);
            command.Parameters.AddWithValue("$global", globalReminders ?? string.Empty);
            command.Parameters.AddWithValue("$setup", setup);
            command.Parameters.AddWithValue("$jinxes", jinxes ?? string.Empty);
            command.Parameters.AddWithValue("$integrations", integrations ?? string.Empty);
            command.CommandText = "INSERT INTO Characters VALUES($serverId, $id, $name, $team, $ability, 'custom', $images, $flavour, $firstWake, $firstRemind, $otherWake, $otherRemind, $local, $global, $setup, $jinxes, $integrations) ON CONFLICT DO UPDATE SET Name = $name, Team = $team, Ability = $ability, Images = $images, Flavour = $flavour, FirstNight = $firstWake, FirstNightReminder = $firstRemind, OtherNight = $otherWake, OtherNightReminder = $otherRemind, RemindersLocal = $local, RemindersGlobal = $global, Setup = $setup, Jinxes = $jinxes, Integrations = $integrations";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomCharacterData(ulong id, string characterId, string name, Team team, string abilityText, IEnumerable<Uri> imageUrls = null, string flavourText = null, int firstWake = 0, string firstReminder = null, int otherWake = 0, string otherReminder = null, IEnumerable<string> localReminders = null, IEnumerable<string> globalReminders = null, bool setup = false, IEnumerable<Jinx> jinxes = null, IEnumerable<CharacterIntegration> integrations = null)
    {
        return await SetCustomCharacterData(id.ToString(), characterId.ToString(), name, team.ToString().ToLower(), abilityText, imageUrls?.Select(x => x.AbsoluteUri).NullableJoin('\t'), flavourText, firstWake, firstReminder, otherWake, otherReminder, localReminders.NullableJoin('\t'), globalReminders.NullableJoin('\t'), Convert.ToInt32(setup), jinxes.NullableJoin('\t'), integrations.NullableJoin('\t'));
    }
    internal static async Task<bool> SetCustomCharacterData(ulong id, Character customCharacter)
    {
        return await SetCustomCharacterData(id, customCharacter.Id, customCharacter.Name, customCharacter.Team, customCharacter.Ability, customCharacter.Images, customCharacter.Flavour, customCharacter.FirstNight, customCharacter.FirstNightReminder, customCharacter.OtherNight, customCharacter.OtherNightReminder, customCharacter.Reminders, customCharacter.GlobalReminders, customCharacter.Setup, customCharacter.Jinxes, customCharacter.Special);
    }
    private static async Task<string[]> GetCustomCharacterIds(string id, string team, string edition)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Id FROM Characters WHERE ServerId = $id AND (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> ids = [];
            while (await reader.ReadAsync())
            {
                ids.Add(reader.GetString(0));
            }
            return [.. ids];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return [];
    }
    internal static async Task<string[]> GetCustomCharacterIds(ulong id, Team? team = null, string edition = null)
    {
        return await GetCustomCharacterIds(id.ToString(), team?.ToString().ToLower(), edition);
    }
    private static async Task<string[]> GetCustomCharacterNames(string id, string team, string edition)
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$edition", edition ?? string.Empty);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Name FROM Characters WHERE ServerId = $id AND (LENGTH($edition) = 0 OR Edition = $edition) AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> ids = [];
            while (await reader.ReadAsync())
            {
                ids.Add(reader.GetString(0));
            }
            result = [.. ids];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string[]> GetCustomCharacterNames(ulong id, Team? team = null, string edition = null)
    {
        return await GetCustomCharacterNames(id.ToString(), team?.ToString().ToLower(), edition);
    }
    private static async Task<Character[]> GetCustomCharacters(string id, string team)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$team", team ?? string.Empty);
            command.CommandText = "SELECT Id, Name, Team, Ability, Images, Flavour, FirstNight, FirstNightReminder, OtherNight, OtherNightReminder, RemindersLocal, RemindersGlobal, Setup, Jinxes, Integrations FROM Characters WHERE ServerId = $id AND (LENGTH($team) = 0 OR Team = $team) ORDER BY rowid";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<Character> characters = [];
            while (await reader.ReadAsync())
            {
                string characterId = reader.GetString(0);
                string cacheId = string.Join('\t', id, characterId);
                if (DeBOTCBot.Cache.TryGetValue(cacheId, out Character character) && character != null)
                {
                    characters.Add(character);
                    continue;
                }
                characters.Add(DeBOTCBot.Cache.Set<Character>(cacheId, new(characterId, reader.GetString(1), reader.GetString(2), reader.GetString(3), "custom", reader.GetString(4).Split('\t'), reader.GetString(5), reader.GetInt32(6), reader.GetString(7), reader.GetInt32(8), reader.GetString(9), reader.GetString(10).Split('\t'), reader.GetString(11).Split('\t'), reader.GetBoolean(12), reader.GetString(13).Split('\t'), reader.GetString(14).Split('\t')), DeBUtils.NonEphemeralOptions));
            }
            return [..characters];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return [];
    }
    internal static async Task<Character[]> GetCustomCharacters(ulong id, Team? team = null)
    {
        return await GetCustomCharacters(id.ToString(), team?.ToString().ToLower());
    }
    private static async Task<bool> RemoveCustomCharacter(string id, string characterId)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$characterId", characterId ?? string.Empty);
            command.CommandText = "DELETE FROM Characters WHERE Id = $characterId AND ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomCharacter(ulong id, string characterId)
    {
        return await RemoveCustomCharacter(id.ToString(), characterId);
    }
    private static async Task<bool> RemoveCustomCharacters(string id)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "DELETE FROM Characters WHERE ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomCharacters(ulong id)
    {
        return await RemoveCustomCharacters(id.ToString());
    }
    internal static async Task<bool> IsVanillaScript(string nameOrId)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$nameOrId", nameOrId ?? string.Empty);
            command.CommandText = "SELECT COUNT(Name) FROM VanillaScripts WHERE Id = $nameOrId OR Name LIKE $nameOrId LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                return Convert.ToBoolean(value);
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return false;
    }
    internal static async Task<ScriptFull> GetScript(string nameOrId)
    {
        nameOrId ??= string.Empty;
        if (DeBOTCBot.Cache.TryGetValue(nameOrId, out ScriptFull json))
        {
            return json;
        }
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$nameOrId", nameOrId);
            command.CommandText = "SELECT Id, Name, Logo, Almanac, Characters FROM VanillaScripts WHERE Id = $nameOrId OR Name LIKE $nameOrId LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return default;
            }
            string id = reader.GetString(0);
            json = DeBOTCBot.Cache.Set(id, new ScriptFull(new ScriptData(id, reader.GetString(1), DeBUtils.UriCreate(reader.GetString(2)), DeBUtils.UriCreate(reader.GetString(3))), reader.GetString(4).Split('\t')));
            await transaction.CommitAsync();
            return json;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return default;
    }
    internal static async Task<string> GetScriptName(string id)
    {
        id ??= string.Empty;
        if (DeBOTCBot.Cache.TryGetValue(id, out ScriptFull json))
        {
            return json.Script.Name;
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Name FROM VanillaScripts WHERE Id = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                return value.ToString();
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return id;
    }
    internal static async Task<ScriptFull[]> GetScripts()
    {
        ScriptFull[] result = null;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "SELECT Id, Name, Logo, Almanac, Characters FROM VanillaScripts";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<ScriptFull> scripts = [];
            while (await reader.ReadAsync())
            {
                string id = reader.GetString(0) ?? string.Empty;
                if (DeBOTCBot.Cache.TryGetValue(id, out ScriptFull json))
                {
                    scripts.Add(json);
                    continue;
                }
                scripts.Add(DeBOTCBot.Cache.Set<ScriptFull>(id, new(new ScriptData(id, reader.GetString(1), DeBUtils.UriCreate(reader.GetString(2)), DeBUtils.UriCreate(reader.GetString(3))), reader.GetString(4).Split('\t')), DeBUtils.NonEphemeralOptions));
            }
            await transaction.CommitAsync();
            result = [.. scripts];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return result;
    }
    internal static async Task<string[]> GetScriptNames()
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "SELECT Name FROM VanillaScripts";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> scripts = [];
            while (await reader.ReadAsync())
            {
                scripts.Add(reader.GetString(0));
            }
            result = [.. scripts];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    private static async Task<bool> SetScript(string id, string name, string logo, string almanac, string characters)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$logo", logo ?? string.Empty);
            command.Parameters.AddWithValue("$almanac", almanac ?? string.Empty);
            command.Parameters.AddWithValue("$characters", characters ?? string.Empty);
            command.CommandText = "INSERT INTO VanillaScripts VALUES($id, $name, $logo, $almanac, $characters) ON CONFLICT DO UPDATE SET Name = $name, Logo = $logo, Almanac = $almanac, Characters = $characters";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetScript(string id, string name, Uri logo, Uri almanac, IEnumerable<string> characters)
    {
        return await SetScript(id, name, logo?.AbsoluteUri, almanac?.AbsoluteUri, characters.NullableJoin('\t'));
    }
    internal static async Task<bool> SetScript(ScriptFull scriptJson)
    {
        if (scriptJson.Script.IsCustom)
        {
            return false;
        }
        return await SetScript(scriptJson.Script.Id, scriptJson.Script.Name, scriptJson.Script.Logo, scriptJson.Script.Almanac, scriptJson.AllIds);
    }
    private static async Task<ScriptFull> GetCustomScript(string id, string name, string author)
    {
        name ??= string.Empty;
        author ??= string.Empty;
        string cacheId = DeBUtils.ScriptCacheId(id, name, author);
        if (DeBOTCBot.Cache.TryGetValue(cacheId, out ScriptFull json) || await IsVanillaScript(name))
        {
            return json;
        }
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name);
            command.Parameters.AddWithValue("$author", author);
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "SELECT Author, Logo, HideTitle, Background, Almanac, Bootlegger, FirstNight, OtherNight, Characters FROM Scripts WHERE ServerId = $id AND Name LIKE $name AND (Author LIKE $author OR $author = $empty) LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                await transaction.RollbackAsync();
                return default;
            }
            string[] characterStrings = reader.GetString(8).Split('\t');
            List<string> vanillaCharacters = [];
            List<Character> customCharacters = [];
            for (int i = 0; i < characterStrings.Length; i++)
            {
                string characterId = characterStrings[i];
                if (BOTCData.CharacterIds.Contains(characterId))
                {
                    vanillaCharacters.Add(characterId);
                    continue;
                }
                customCharacters.Add(await GetCustomCharacter(id, characterId));
            }
            author = reader.GetString(0);
            if (string.IsNullOrWhiteSpace(author))
            {
                cacheId = DeBUtils.ScriptCacheId(id, name);
            }
            else
            {
                DeBOTCBot.Cache.Remove(cacheId);
                cacheId = DeBUtils.ScriptCacheId(id, name, author);
            }
            json = DeBOTCBot.Cache.Set<ScriptFull>(cacheId, new(new CustomScriptData(name, author, DeBUtils.UriCreate(reader.GetString(1)), reader.GetBoolean(2), DeBUtils.UriCreate(reader.GetString(3)), DeBUtils.UriCreate(reader.GetString(4)), reader.GetString(5).Split('\t'), reader.GetString(6).Split('\t'), reader.GetString(7).Split('\t')), vanillaCharacters, customCharacters), DeBUtils.NonEphemeralOptions);
            await transaction.CommitAsync();
            return json;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return default;
    }
    internal static async Task<ScriptFull> GetCustomScript(ulong id, string name, string author = null)
    {
        return await GetCustomScript(id.ToString(), name, author);
    }
    internal static async Task<ScriptFull> GetAnyScript(string scriptNameOrId, ulong? id = null, string author = null)
    {
        if (id == null || BOTCData.Scripts.Contains(scriptNameOrId))
        {
            return await GetScript(scriptNameOrId);
        }
        return await GetCustomScript(id.Value, scriptNameOrId, author);
    }
    private static async Task<bool> CustomScriptExists(string name, string id, string author)
    {
        name ??= string.Empty;
        author ??= string.Empty;
        string cacheId = DeBUtils.ScriptCacheId(id, name, author);
        if (DeBOTCBot.Cache.TryGetValue(cacheId, out _) || await IsVanillaScript(name))
        {
            return true;
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name);
            command.Parameters.AddWithValue("$author", author);
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "SELECT Count(Name) FROM Scripts WHERE ServerId = $id AND Name LIKE $name AND ($author = $empty OR Author LIKE $author) LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                return Convert.ToBoolean(value);
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return default;
    }
    internal static async Task<bool> CustomScriptExists(string name, ulong? id = null, string author = null)
    {
        return await CustomScriptExists(name, id.Value.ToString(), author);
    }
    internal static async Task<bool> AnyScriptExists(string scriptNameOrId, ulong? id = null, string author = null)
    {
        bool isVanilla = await IsVanillaScript(scriptNameOrId);
        if (isVanilla || !id.HasValue)
        {
            return isVanilla;
        }
        return await CustomScriptExists(scriptNameOrId, id, author);
    }
    private static async Task<ScriptFull[]> GetCustomScripts(string id)
    {
        ScriptFull[] result = null;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Name, Author, Logo, HideTitle, Background, Almanac, Bootlegger, FirstNight, OtherNight, Characters FROM Scripts ORDER BY Author, Name";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<ScriptFull> scripts = [];
            while (await reader.ReadAsync())
            {
                string name = reader.GetString(0);
                string author = reader.GetString(1);
                string cacheId = DeBUtils.ScriptCacheId(id, name, author);
                if (DeBOTCBot.Cache.TryGetValue(cacheId, out ScriptFull json))
                {
                    scripts.Add(json);
                    continue;
                }
                List<string> vanilla = [];
                List<Character> custom = [];
                string[] characters = reader.GetString(9).Split('\t');
                for (int i = 0; i < characters.Length; i++)
                {
                    string characterId = characters[i];
                    if (BOTCData.CharacterIds.Contains(characterId))
                    {
                        vanilla.Add(characterId);
                        continue;
                    }
                    custom.Add(await GetCustomCharacter(id, characterId));
                }
                scripts.Add(DeBOTCBot.Cache.Set(cacheId, new ScriptFull(new CustomScriptData(name, author, DeBUtils.UriCreate(reader.GetString(2)), reader.GetBoolean(3), DeBUtils.UriCreate(reader.GetString(4)), DeBUtils.UriCreate(reader.GetString(5)), reader.GetString(6).Split('\t'), reader.GetString(7).Split('\t'), reader.GetString(8).Split('\t')), vanilla, custom), DeBUtils.NonEphemeralOptions));
            }
            await transaction.CommitAsync();
            result = [.. scripts];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return result;
    }
    internal static async Task<ScriptFull[]> GetCustomScripts(ulong id)
    {
        return await GetCustomScripts(id.ToString());
    }
    private static async Task<string[]> GetCustomScriptNames(string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Name FROM Scripts WHERE ServerId = $id ORDER BY Name, Author";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> scripts = [];
            while (await reader.ReadAsync())
            {
                scripts.Add(reader.GetString(0));
            }
            return [.. scripts];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return [];
    }
    internal static async Task<string[]> GetCustomScriptNames(ulong id)
    {
        return await GetCustomScriptNames(id.ToString());
    }
    private static async Task<string[]> GetCustomScriptAuthors(string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT Author FROM Scripts WHERE ServerId = $id ORDER BY Author, Name";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> authors = [];
            while (await reader.ReadAsync())
            {
                string author = reader.GetString(0);
                if (author == string.Empty)
                {
                    continue;
                }
                authors.Add(author);
            }
            return [.. authors];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return [];
    }
    internal static async Task<string[]> GetCustomScriptAuthors(ulong id)
    {
        return await GetCustomScriptAuthors(id.ToString());
    }
    private static async Task<bool> SetCustomScriptNameAuthor(string id, string oldName, string oldAuthor, string newName, string newAuthor)
    {
        bool success = false;
        try
        {
            bool nameDone = false;
            bool authorDone = false;
            using SqliteCommand command = Connection.CreateCommand();
            StringBuilder commandText = new("UPDATE Scripts SET ");
            if (newName != null)
            {
                command.Parameters.AddWithValue("$newName", newName);
                commandText.Append("Name = $newName");
                nameDone = true;
            }
            if (newAuthor != null)
            {
                command.Parameters.AddWithValue("$newAuthor", newAuthor);
                if (nameDone)
                {
                    commandText.Append(", ");
                }
                commandText.Append("Author = $newAuthor");
                authorDone = true;
            }
            if (!nameDone && !authorDone)
            {
                return false;
            }
            command.CommandText= commandText.Append(" WHERE ServerId = $id AND Name = $oldName AND Author = $oldAuthor").ToString();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$oldName", oldName ?? string.Empty);
            command.Parameters.AddWithValue("$oldAuthor", oldAuthor ?? string.Empty);
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptName(ulong id, string newName, string oldName, string oldAuthor = null)
    {
        return await SetCustomScriptNameAuthor(id.ToString(), oldName, oldAuthor, newName, null);
    }
    internal static async Task<bool> SetCustomScriptAuthor(ulong id, string newAuthor, string oldName, string oldAuthor = null)
    {
        return await SetCustomScriptNameAuthor(id.ToString(), oldName, oldAuthor, null, newAuthor);
    }
    internal static async Task<bool> SetCustomScriptNameAuthor(ulong id, string oldName, string oldAuthor = null, string newName = null, string newAuthor = null)
    {
        return await SetCustomScriptNameAuthor(id.ToString(), oldName, oldAuthor, newName, newAuthor);
    }
    private static async Task<bool> SetCustomScriptLogo(string id, string name, string author, string logo)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$logo", logo ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET Logo = $logo WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptLogo(ulong id, string name, string author, Uri logo)
    {
        return await SetCustomScriptLogo(id.ToString(), name, author, logo?.AbsoluteUri);
    }
    private static async Task<bool> SetCustomScriptHideTitle(string id, string name, string author, int hideTitle)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$hideTitle", hideTitle);
            command.CommandText = "UPDATE Scripts SET HideTitle = $hideTitle WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptHideTitle(ulong id, string name, string author, bool hideTitle)
    {
        return await SetCustomScriptHideTitle(id.ToString(), name, author, Convert.ToInt32(hideTitle));
    }
    private static async Task<bool> SetCustomScriptBackground(string id, string name, string author, string background)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$background", background ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET Background = $background WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptBackground(ulong id, string name, string author, Uri background)
    {
        return await SetCustomScriptBackground(id.ToString(), name, author, background?.AbsoluteUri);
    }
    private static async Task<bool> SetCustomScriptAlmanac(string id, string name, string author, string almanac)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$almanac", almanac ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET Almanac = $almanac WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptAlmanac(ulong id, string name, string author, Uri almanac)
    {
        return await SetCustomScriptAlmanac(id.ToString(), name, author, almanac?.AbsoluteUri);
    }
    private static async Task<bool> SetCustomScriptBootlegger(string id, string name, string author, string bootlegger)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$bootlegger", bootlegger ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET Bootlegger = $bootlegger WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptBootlegger(ulong id, string name, string author, IEnumerable<string> bootlegger)
    {
        return await SetCustomScriptBootlegger(id.ToString(), name, author, bootlegger.NullableJoin('\t'));
    }
    private static async Task<bool> AddCustomScriptBootlegger(string id, string name, string author, string bootlegger)
    {
        if (string.IsNullOrWhiteSpace(bootlegger))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$bootlegger", bootlegger.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.CommandText = "UPDATE Servers SET Bootlegger = TRIM(CONCAT(Bootlegger, $tab, $bootlegger), $tab) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(Bootlegger, $bootlegger) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddCustomScriptBootlegger(ulong id, string name, string author, string bootlegger)
    {
        return await AddCustomScriptBootlegger(id.ToString(), name, author, bootlegger);
    }
    internal static async Task<bool> AddCustomScriptBootleggers(ulong id, string name, string author, IEnumerable<string> bootleggers)
    {
        if (bootleggers.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string bootlegger in bootleggers)
            {
                success |= await AddCustomScriptBootlegger(id, name, author, bootlegger);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveCustomScriptBootlegger(string id, string name, string author, string bootlegger)
    {
        if (string.IsNullOrWhiteSpace(bootlegger))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$bootlegger", bootlegger.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "UPDATE Scripts SET Bootlegger = REPLACE(REPLACE(REPLACE(Bootlegger, $tab || $bootlegger, $empty), $session || $tab, $empty), $bootlegger, $empty) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(Bootlegger, $bootlegger) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomScriptBootlegger(ulong id, string name, string author, string bootlegger)
    {
        return await RemoveCustomScriptBootlegger(id.ToString(), name, author, bootlegger);
    }
    internal static async Task<bool> RemoveCustomScriptBootleggers(ulong id, string name, string author, IEnumerable<string> bootleggers)
    {
        if (bootleggers.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string bootlegger in bootleggers)
            {
                success |= await RemoveCustomScriptBootlegger(id, name, author, bootlegger);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> SetCustomScriptFirstNight(string id, string name, string author, string firstNight)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$firstNight", firstNight ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET FirstNight = $firstNight WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptFirstNight(ulong id, string name, string author, IEnumerable<string> firstNight)
    {
        return await SetCustomScriptFirstNight(id.ToString(), name, author, firstNight.NullableJoin('\t'));
    }
    private static async Task<bool> AddCustomScriptFirstNightEntry(string id, string name, string author, string firstNightEntry)
    {
        if (string.IsNullOrWhiteSpace(firstNightEntry))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$firstNightEntry", firstNightEntry.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.CommandText = "UPDATE Servers SET FirstNight = TRIM(CONCAT(FirstNight, $tab, $firstNightEntry), $tab) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(FirstNight, $firstNightEntry) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddCustomScriptFirstNightEntry(ulong id, string name, string author, string firstNightEntry)
    {
        return await AddCustomScriptFirstNightEntry(id.ToString(), name, author, firstNightEntry);
    }
    internal static async Task<bool> AddCustomScriptFirstNightEntries(ulong id, string name, string author, IEnumerable<string> firstNightEntries)
    {
        if (firstNightEntries.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string firstNightEntry in firstNightEntries)
            {
                success |= await AddCustomScriptFirstNightEntry(id, name, author, firstNightEntry);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveCustomScriptFirstNightEntry(string id, string name, string author, string firstNightEntry)
    {
        if (string.IsNullOrWhiteSpace(firstNightEntry))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$firstNightEntry", firstNightEntry.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "UPDATE Scripts SET FirstNight = REPLACE(REPLACE(REPLACE(FirstNight, $tab || $firstNightEntry, $empty), $session || $tab, $empty), $firstNightEntry, $empty) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(FirstNight, $firstNightEntry) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomScriptFirstNightEntry(ulong id, string name, string author, string firstNightEntry)
    {
        return await RemoveCustomScriptFirstNightEntry(id.ToString(), name, author, firstNightEntry);
    }
    internal static async Task<bool> RemoveCustomScriptFirstNightEntries(ulong id, string name, string author, IEnumerable<string> firstNightEntries)
    {
        if (firstNightEntries.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string firstNightEntry in firstNightEntries)
            {
                success |= await RemoveCustomScriptFirstNightEntry(id, name, author, firstNightEntry);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> SetCustomScriptOtherNight(string id, string name, string author, string otherNight)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$otherNight", otherNight ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET OtherNight = $otherNight WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptOtherNight(ulong id, string name, string author, IEnumerable<string> otherNight)
    {
        return await SetCustomScriptOtherNight(id.ToString(), name, author, otherNight.NullableJoin('\t'));
    }
    private static async Task<bool> AddCustomScriptOtherNightEntry(string id, string name, string author, string otherNightEntry)
    {
        if (string.IsNullOrWhiteSpace(otherNightEntry))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$otherNightEntry", otherNightEntry.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.CommandText = "UPDATE Servers SET OtherNight = TRIM(CONCAT(OtherNight, $tab, $otherNightEntry), $tab) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(OtherNight, $otherNightEntry) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddCustomScriptOtherNightEntry(ulong id, string name, string author, string otherNightEntry)
    {
        return await AddCustomScriptOtherNightEntry(id.ToString(), name, author, otherNightEntry);
    }
    internal static async Task<bool> AddCustomScriptOtherNightEntries(ulong id, string name, string author, IEnumerable<string> otherNightEntries)
    {
        if (otherNightEntries.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string otherNightEntry in otherNightEntries)
            {
                success |= await AddCustomScriptOtherNightEntry(id, name, author, otherNightEntry);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveCustomScriptOtherNightEntry(string id, string name, string author, string otherNightEntry)
    {
        if (string.IsNullOrWhiteSpace(otherNightEntry))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$otherNightEntry", otherNightEntry.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "UPDATE Scripts SET OtherNight = REPLACE(REPLACE(REPLACE(OtherNight, $tab || $otherNightEntry, $empty), $session || $tab, $empty), $otherNightEntry, $empty) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(OtherNight, $otherNightEntry) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomScriptOtherNightEntry(ulong id, string name, string author, string otherNightEntry)
    {
        return await RemoveCustomScriptOtherNightEntry(id.ToString(), name, author, otherNightEntry);
    }
    internal static async Task<bool> RemoveCustomScriptOtherNightEntries(ulong id, string name, string author, IEnumerable<string> otherNightEntries)
    {
        if (otherNightEntries.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string otherNightEntry in otherNightEntries)
            {
                success |= await RemoveCustomScriptOtherNightEntry(id, name, author, otherNightEntry);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> SetCustomScriptCharacters(string id, string name, string author, string characters)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$characters", characters ?? string.Empty);
            command.CommandText = "UPDATE Scripts SET Characters = $characters WHERE ServerId = $id AND Name = $name AND Author = $author";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptCharacters(ulong id, string name, string author, IEnumerable<string> characters)
    {
        return await SetCustomScriptCharacters(id.ToString(), name, author, characters.NullableJoin('\t'));
    }
    private static async Task<bool> AddCustomScriptCharacter(string id, string name, string author, string character)
    {
        if (string.IsNullOrWhiteSpace(character))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$character", character.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.CommandText = "UPDATE Servers SET Characters = TRIM(CONCAT(Characters, $tab, $character), $tab) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(Characters, $character) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddCustomScriptCharacter(ulong id, string name, string author, string character)
    {
        return await AddCustomScriptCharacter(id.ToString(), name, author, character);
    }
    internal static async Task<bool> AddCustomScriptCharacters(ulong id, string name, string author, IEnumerable<string> characters)
    {
        if (characters.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string character in characters)
            {
                success |= await AddCustomScriptCharacter(id, name, author, character);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveCustomScriptCharacter(string id, string name, string author, string character)
    {
        if (string.IsNullOrWhiteSpace(character))
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$character", character.Replace("\t", string.Empty));
            command.Parameters.AddWithValue("$tab", "\t");
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "UPDATE Scripts SET Characters = REPLACE(REPLACE(REPLACE(Characters, $tab || $character, $empty), $session || $tab, $empty), $character, $empty) WHERE ServerId = $id AND Name = $name AND Author = $author AND INSTR(Characters, $character) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomScriptCharacter(ulong id, string name, string author, string character)
    {
        return await RemoveCustomScriptCharacter(id.ToString(), name, author, character);
    }
    internal static async Task<bool> RemoveCustomScriptCharacters(ulong id, string name, string author, IEnumerable<string> characters)
    {
        if (characters.NullIfEmpty() == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string character in characters)
            {
                success |= await RemoveCustomScriptCharacter(id, name, author, character);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> SetCustomScriptData(string id, string name, string author, string logo, int hideTitle, string background, string almanac, string bootlegger, string firstNight, string otherNight, string characters)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name ?? string.Empty);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$logo", logo ?? string.Empty);
            command.Parameters.AddWithValue("$hideTitle", hideTitle);
            command.Parameters.AddWithValue("$background", background ?? string.Empty);
            command.Parameters.AddWithValue("$almanac", almanac ?? string.Empty);
            command.Parameters.AddWithValue("$bootlegger", bootlegger ?? string.Empty);
            command.Parameters.AddWithValue("$firstNight", firstNight ?? string.Empty);
            command.Parameters.AddWithValue("$otherNight", otherNight ?? string.Empty);
            command.Parameters.AddWithValue("$characters", characters ?? string.Empty);
            command.CommandText = "INSERT INTO Scripts VALUES($id, $name, $author, $logo, $hideTitle, $background, $almanac, $bootlegger, $firstNight, $otherNight, $characters) ON CONFLICT DO UPDATE SET Logo = $logo, HideTitle = $hideTitle, Background = $background, Almanac = $almanac, Bootlegger = $bootlegger, FirstNight = $firstNight, OtherNight = $otherNight, Characters = $characters";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCustomScriptData(ulong id, string name, string author, Uri logo = null, bool hideTitle = false, Uri background = null, Uri almanac = null, IEnumerable<string> bootlegger = null, IEnumerable<string> firstNight = null, IEnumerable<string> otherNight = null, IEnumerable<string> characters = null)
    {
        return await SetCustomScriptData(id.ToString(), name, author, logo?.AbsoluteUri, Convert.ToInt32(hideTitle), background?.AbsoluteUri, almanac?.AbsoluteUri, bootlegger.NullableJoin('\t'), firstNight.NullableJoin('\t'), otherNight.NullableJoin('\t'), characters.NullableJoin('\t'));
    }
    internal static async Task<bool> SetCustomScriptData(ulong id, ScriptFull scriptJson)
    {
        CustomScriptData customScript = scriptJson.CustomScript;
        if (customScript == null)
        {
            return false;
        }
        bool success = true;
        if (scriptJson.CustomCharacters != null)
        {
            for (int i = 0; i < scriptJson.CustomCharacters.Count; i++)
            {
                success &= await SetCustomCharacterData(id, scriptJson.CustomCharacters[i]);
            }
        }
        return await SetCustomScriptData(id, customScript.Name, customScript.Author, customScript.Logo, customScript.HideTitle, customScript.Background, customScript.Almanac, customScript.Bootlegger, customScript.FirstNight, customScript.OtherNight, scriptJson.AllIds) && success;
    }
    private static async Task<bool> RemoveCustomScript(string id, string name, string author)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", name);
            command.Parameters.AddWithValue("$author", author ?? string.Empty);
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "DELETE FROM Scripts WHERE ServerId = $id AND Name = $name AND ($author = $empty OR Author = $author)";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomScript(ulong id, string name, string author = null)
    {
        return await RemoveCustomScript(id.ToString(), name, author);
    }
    private static async Task<bool> RemoveCustomScripts(string id)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "DELETE FROM Scripts WHERE ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCustomScripts(ulong id)
    {
        return await RemoveCustomScripts(id.ToString());
    }
    internal static async Task<bool> SetAllFirstOrder(IEnumerable<string> characterIds)
    {
        if (characterIds == null)
        {
            return false;
        }
        bool success = false;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            int i = 0;
            foreach (string characterId in characterIds)
            {
                success &= await SetFirstOrder(i, characterId);
                i++;
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    internal static async Task<bool> SetFirstOrder(int index, string id)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$index", index);
            command.Parameters.AddWithValue("$id", id ?? string.Empty);
            command.CommandText = "INSERT INTO FirstOrder VALUES($index, $id) ON CONFLICT DO UPDATE SET Id = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<int> GetFirstOrderOf(string id)
    {
        int result = -1;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id ?? string.Empty);
            command.CommandText = "SELECT OrderIndex FROM FirstOrder WHERE Id = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                result = Convert.ToInt32(value);
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string> GetFirstOrderAt(int index)
    {
        string result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$index", index);
            command.CommandText = "SELECT Id FROM FirstOrder WHERE OrderIndex = $index LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull)
            {
                result = value.ToString();
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string[]> GetFirstOrder()
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "SELECT Id FROM FirstOrder ORDER BY OrderIndex";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> order = [];
            while (await reader.ReadAsync())
            {
                order.Add(reader.GetString(0));
            }
            result = [.. order];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<bool> SetAllOtherOrder(IEnumerable<string> characterIds)
    {
        if (characterIds == null)
        {
            return false;
        }
        bool success = false;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            int i = 0;
            foreach (string characterId in characterIds)
            {
                success &= await SetOtherOrder(i, characterId);
                i++;
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    internal static async Task<bool> SetOtherOrder(int index, string id)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$index", index);
            command.Parameters.AddWithValue("$id", id ?? string.Empty);
            command.CommandText = "INSERT OR REPLACE INTO OtherOrder VALUES($index, $id) ON CONFLICT DO UPDATE SET Id = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<int> GetOtherOrderOf(string id)
    {
        int result = -1;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id ?? string.Empty);
            command.CommandText = "SELECT OrderIndex FROM OtherOrder WHERE Id = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                result = Convert.ToInt32(value);
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string> GetOtherOrderAt(int index)
    {
        string result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$index", index);
            command.CommandText = "SELECT Id FROM OtherOrder WHERE OrderIndex = $index LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull)
            {
                result = value.ToString();
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<string[]> GetOtherOrder()
    {
        string[] result = null;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "SELECT Id FROM OtherOrder ORDER BY OrderIndex";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            List<string> order = [];
            while (await reader.ReadAsync())
            {
                order.Add(reader.GetString(0));
            }
            result = [.. order];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<bool> SetAllOrder(bool first, IEnumerable<string> characterIds)
    {
        return first ? await SetAllFirstOrder(characterIds) : await SetAllOtherOrder(characterIds);
    }
    internal static async Task<bool> SetOrder(bool first, int index, string id)
    {
        return first ? await SetFirstOrder(index, id) : await SetOtherOrder(index, id);
    }
    internal static async Task<int> GetOrderOf(bool first, string id)
    {
        return first ? await GetFirstOrderOf(id) : await GetOtherOrderOf(id);
    }
    internal static async Task<string> GetOrderAt(bool first, int index)
    {
        return first ? await GetFirstOrderAt(index) : await GetOtherOrderAt(index);
    }
    internal static async Task<string[]> GetOrder(bool first)
    {
        return first ? await GetFirstOrder() : await GetOtherOrder();
    }
    internal static async Task<bool> ClearAll()
    {
        bool success = false;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.CommandText = "DELETE FROM Servers";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM GameInfos";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM Characters";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM Scripts";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM VanillaCharacters";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM VanillaScripts";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM FirstOrder";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM OtherOrder";
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
            success = true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong while clearing the database!");
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> ClearTables(string id)
    {
        bool success = false;
        using DbTransaction transaction = await Connection.BeginTransactionAsync();
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "DELETE FROM Servers WHERE ServerId = $id";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM GameInfos WHERE ServerId = $id";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM Characters WHERE ServerId = $id";
            await command.ExecuteNonQueryAsync();
            command.CommandText = "DELETE FROM Scripts WHERE ServerId = $id";
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
            success = true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong while clearing the server data with ID \"{arg0}\"!", id);
            await transaction.RollbackAsync();
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    internal static async Task<bool> ClearTables(ulong id)
    {
        return await ClearTables(id.ToString());
    }
    private static async Task<bool> HasServer(string id)
    {
        bool result = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT COUNT(ServerId) FROM Servers WHERE ServerId = $id";
            object value = await command.ExecuteScalarAsync();
            if (value is not DBNull && value != null)
            {
                result = Convert.ToBoolean(value);
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static async Task<bool> HasServer(ulong id)
    {
        return await HasServer(id.ToString());
    }
    private static async Task<bool> AddServerEntry(string id)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$empty", string.Empty);
            command.CommandText = "INSERT OR IGNORE INTO Servers VALUES($id, $empty, $empty, $empty, $empty)";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddServerEntry(ulong id)
    {
        return await AddServerEntry(id.ToString());
    }
    private static async Task<bool> RemoveServer(string id)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "DELETE FROM GameInfos WHERE INSTR((SELECT ExistingGameInfos FROM Servers WHERE ServerId = $id LIMIT 1), MessageId) > 0";
            success |= await command.ExecuteNonQueryAsync() > 0;
            command.CommandText = "DELETE FROM CharacterInfos WHERE INSTR((SELECT ExistingCharacterInfos FROM Servers WHERE ServerId = $id LIMIT 1), MessageId) > 0";
            success |= await command.ExecuteNonQueryAsync() > 0;
            command.CommandText = "DELETE FROM ScriptInfos WHERE INSTR((SELECT ExistingScriptInfos FROM Servers WHERE ServerId = $id LIMIT 1), MessageId) > 0";
            success |= await command.ExecuteNonQueryAsync() > 0;
            command.CommandText = "DELETE FROM Servers WHERE Id = $id";
            success |= await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveServer(ulong id)
    {
        return await RemoveServer(id.ToString());
    }
    private static async Task<ulong[]> GetServerGameMessageInfos(string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT ExistingGameInfos FROM Servers WHERE ServerId = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value == null || value is DBNull)
            {
                return [];
            }
            string[] infoStrings = value.ToString().Split(',');
            HashSet<ulong> results = [];
            for (int i = 0; i < infoStrings.Length; i++)
            {
                string infoString = infoStrings[i];
                if (!ulong.TryParse(infoString, out ulong info))
                {
                    continue;
                }
                results.Add(info);
            }
            return [.. results];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return [];
    }
    internal static async Task<ulong[]> GetServerGameMessageInfos(ulong id)
    {
        return await GetServerGameMessageInfos(id.ToString());
    }
    private static async Task<string[]> GetServerSessions(string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT KnownSessions FROM Servers WHERE ServerId = $id LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return [];
            }
            string[] result = [.. reader.GetString(0).Split(',').Where(x => !string.IsNullOrWhiteSpace(x)).Order()];
            await reader.CloseAsync();
            return result;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            return [];
        }
    }
    internal static async Task<string[]> GetServerSessions(ulong id)
    {
        return await GetServerSessions(id.ToString());
    }
    private static async Task<bool> SetServerSessions(string id, string sessions)
    {
        if (sessions == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$sessions", sessions);
            command.CommandText = "UPDATE Servers SET KnownSessions = $sessions WHERE ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetServerSessions(ulong id, IEnumerable<string> sessions)
    {
        return await SetServerSessions(id.ToString(), sessions.NullableJoin('\t'));
    }
    private static async Task<bool> SetServerGameMessageInfos(string id, string infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$infos", infos);
            command.CommandText = "UPDATE Servers SET ExistingGameInfos = $infos WHERE ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetServerGameMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        return await SetServerGameMessageInfos(id.ToString(), infos.NullableJoin('\t'));
    }
    private static async Task<bool> AddServerSession(string id, string session)
    {
        if (session == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$session", session.Replace(",", string.Empty));
            command.CommandText = "UPDATE Servers SET KnownSessions = TRIM(CONCAT(KnownSessions, ',', $session), ',') WHERE ServerId = $id AND INSTR(KnownSessions, $session) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddServerSession(ulong id, string session)
    {
        return await AddServerSession(id.ToString(), session);
    }
    internal static async Task<bool> AddServerSessions(ulong id, IEnumerable<string> sessions)
    {
        if (sessions == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string session in sessions)
            {
                success |= await AddServerSession(id, session);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveServerSession(string id, string session)
    {
        if (session == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$session", session.Replace(",", string.Empty));
            command.CommandText = "UPDATE Servers SET KnownSessions = REPLACE(REPLACE(REPLACE(KnownSessions, ',' || $session, ''), $session || ',', ''), $session, '') WHERE ServerId = $id AND INSTR(KnownSessions, $session) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveServerSession(ulong id, string session)
    {
        return await RemoveServerSession(id.ToString(), session);
    }
    internal static async Task<bool> RemoveServerSessions(ulong id, IEnumerable<string> sessions)
    {
        if (sessions == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (string session in sessions)
            {
                success |= await RemoveServerSession(id, session);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> AddServerGameMessageInfo(string id, string info)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$server", id);
            command.Parameters.AddWithValue("$info", info);
            command.CommandText = "UPDATE Servers SET ExistingGameInfos = TRIM(CONCAT(ExistingGameInfos, ',', $info), ',') WHERE Id = $server AND INSTR(ExistingGameInfos, $info) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddServerGameMessageInfo(ulong id, ulong info)
    {
        return await AddServerGameMessageInfo(id.ToString(), info.ToString());
    }
    internal static async Task<bool> AddServerGameMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong info in infos)
            {
                success |= await AddServerGameMessageInfo(id, info);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveServerGameMessageInfo(string id, string info)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$info", info);
            command.CommandText = "UPDATE Servers SET ExistingGameInfos = REPLACE(REPLACE(REPLACE(ExistingGameInfos, ',' || $info, ''), $info || ',', ''), $info, '') WHERE ServerIdId = $id AND INSTR(ExistingGameInfos, $info) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveServerGameMessageInfo(ulong id, ulong info)
    {
        return await RemoveServerGameMessageInfo(id.ToString(), info.ToString());
    }
    internal static async Task<bool> RemoveServerGameMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong info in infos)
            {
                success |= await RemoveServerGameMessageInfo(id, info);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> CheckGameMessages(ServerInfo info, string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT MessageId, ChannelId FROM GameInfos WHERE ServerId = $id LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!ulong.TryParse(reader.GetString(0), out ulong messageId) || !ulong.TryParse(reader.GetString(1), out ulong channelId))
                {
                    continue;
                }
                try
                {
                    await (await (await info.GetServer()).GetChannelAsync(channelId)).GetMessageAsync(messageId);
                }
                catch
                {
                    await RemoveServerGameMessageInfo(info.GuildId, messageId);
                    await RemoveGameMessageInfo(messageId);
                }
            }
            await reader.CloseAsync();
            return true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return false;
    }
    internal static async Task<bool> CheckGameMessages(ServerInfo info, ulong id)
    {
        return await CheckGameMessages(info, id.ToString());
    }
    private static async Task<GameInfoBuilder> GetGameMessageInfo(ServerInfo info, string messageId)
    {
        if (info == null)
        {
            return null;
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$messageId", messageId);
            command.CommandText = "SELECT ChannelId, Session, Interval, ToDelete FROM GameInfos WHERE MessageId = $messageId LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }
            ulong channelId = (ulong)reader.GetInt64(0);
            if (!ulong.TryParse(messageId, out ulong id))
            {
                return null;
            }
            DiscordChannel channel;
            DiscordMessage message;
            try
            {
                channel = await (await info.GetServer()).GetChannelAsync(channelId);
                message = await channel.GetMessageAsync(id);
            }
            catch
            {
                await RemoveServerGameMessageInfo(info.GuildId.ToString(), messageId);
                await RemoveGameMessageInfo(messageId);
                return null;
            }
            GameInfoBuilder result = new(message, new(reader.GetString(1)), reader.GetInt32(2), 0);
            string[] replyStrings = reader.GetString(3).Split(',');
            int requests = 0;
            for (int i = 0; i < replyStrings.Length; i++)
            {
                if (!ulong.TryParse(replyStrings[i], out ulong replyId))
                {
                    continue;
                }
                if (requests % 5 == 0)
                {
                    await Task.Delay(1000);
                }
                try
                {
                    requests++;
                    result.Replies.Add(await channel.GetMessageAsync(replyId));
                }
                catch
                {
                    await RemoveGameMessageInfoReply(id, replyId);
                    continue;
                }
            }
            await reader.CloseAsync();
            return result;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            return null;
        }
    }
    internal static async Task<GameInfoBuilder> GetGameMessageInfo(ServerInfo info, ulong messageId)
    {
        return DeBOTCBot.Cache.Set(messageId, await GetGameMessageInfo(info, messageId.ToString()));
    }
    private static async Task<bool> SetGameMessageInfoData(string id, string messageId, string channelId, string session, int interval, string replyIds)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$channel", channelId);
            command.Parameters.AddWithValue("$session", session ?? string.Empty);
            command.Parameters.AddWithValue("$interval", interval);
            command.Parameters.AddWithValue("$replies", replyIds ?? string.Empty);
            command.CommandText = "INSERT OR REPLACE INTO GameInfos VALUES($id, $message, $channel, $session, $interval, $replies)";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetGameMessageInfoData(ulong id, ulong messageId, ulong channelId, string session, int interval, IEnumerable<ulong> replyIds)
    {
        return await SetGameMessageInfoData(id.ToString(), messageId.ToString(), channelId.ToString(), session, interval, replyIds.NullableJoin('\t'));
    }
    internal static async Task<bool> SetGameMessageInfoData(ulong id, GameInfoBuilder info)
    {
        return await SetGameMessageInfoData(id, info.Id, info.ChannelId, info.Game.sessionId, info.Interval, info.Replies.Select(x => x.Id));
    }
    private static async Task<bool> SetGameMessageInfoSession(string messageId, string session)
    {
        if (session == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$session", session);
            command.CommandText = "UPDATE GameInfos SET Session = $session WHERE MessageId = $message";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetGameMessageInfoSession(ulong messageId, string session)
    {
        return await SetGameMessageInfoSession(messageId.ToString(), session);
    }
    private static async Task<bool> SetGameMessageInfoInterval(string messageId, int interval)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$interval", interval);
            command.CommandText = "UPDATE GameInfos SET Interval = $interval WHERE MessageId = $message";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetGameMessageInfoInterval(ulong messageId, int interval)
    {
        return await SetGameMessageInfoInterval(messageId.ToString(), interval);
    }
    private static async Task<bool> SetGameMessageInfoReplies(string messageId, string replies)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$replies", replies ?? string.Empty);
            command.CommandText = "UPDATE GameInfos SET ToDelete = $replies WHERE MessageId = $message";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetGameMessageInfoReplies(ulong messageId, IEnumerable<ulong> replies)
    {
        return await SetGameMessageInfoReplies(messageId.ToString(), replies.NullableJoin('\t'));
    }
    private static async Task<bool> AddGameMessageInfoReply(string messageId, string reply)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$reply", reply);
            command.CommandText = "UPDATE GameInfos SET ToDelete = TRIM(CONCAT(ToDelete, ',', $reply), ',') WHERE MessageId = $message AND INSTR(ToDelete, $reply) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddGameMessageInfoReply(ulong messageId, ulong reply)
    {
        return await AddGameMessageInfoReply(messageId.ToString(), reply.ToString());
    }
    internal static async Task<bool> AddGameMessageInfoReplies(ulong messageId, IEnumerable<ulong> replies)
    {
        if (replies == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong reply in replies)
            {
                success |= await AddGameMessageInfoReply(messageId, reply);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveGameMessageInfoReply(string messageId, string reply)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$reply", reply);
            command.CommandText = "UPDATE GameInfos SET ToDelete = REPLACE(REPLACE(REPLACE(ToDelete, ',' || $reply, ''), $reply || ',', ''), $reply, '') WHERE MessageId = $message AND INSTR(ToDelete, $reply) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveGameMessageInfoReply(ulong messageId, ulong reply)
    {
        return await RemoveGameMessageInfoReply(messageId.ToString(), reply.ToString());
    }
    internal static async Task<bool> RemoveGameMessageInfoReplies(ulong messageId, IEnumerable<ulong> replies)
    {
        if (replies == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong reply in replies)
            {
                success |= await RemoveGameMessageInfoReply(messageId, reply);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<ulong> RemoveAnyGameMessageInfoReply(string reply)
    {
        ulong messageId = 0;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$reply", reply);
            command.CommandText = "UPDATE GameInfos SET ToDelete = REPLACE(REPLACE(REPLACE(ToDelete, ',' || $reply, ''), $reply || ',', ''), $reply, '') WHERE INSTR(ToDelete, $reply) > 0 RETURNING MessageId";
            object value = await command.ExecuteScalarAsync();
            if (value == null || value is DBNull || !ulong.TryParse(value.ToString(), out messageId))
            {
                return messageId;
            }
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return messageId;
    }
    internal static async Task<ulong> RemoveAnyGameMessageInfoReply(ulong reply)
    {
        return await RemoveAnyGameMessageInfoReply(reply.ToString());
    }
    internal static async Task<bool> RemoveAnyGameMessageInfoReplies(IEnumerable<ulong> replies)
    {
        if (replies == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong reply in replies)
            {
                success |= await RemoveAnyGameMessageInfoReply(reply) != 0;
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveGameMessageInfo(string messageId)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$messageId", messageId);
            command.CommandText = "DELETE FROM GameInfos WHERE MessageId = $messageId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveGameMessageInfo(ulong messageId)
    {
        return await RemoveGameMessageInfo(messageId.ToString());
    }
    internal static async Task<bool> RemoveGameMessageInfos(IEnumerable<ulong> messageIds)
    {
        if (messageIds == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong messageId in messageIds)
            {
                success |= await RemoveGameMessageInfo(messageId);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<ulong[]> GetServerCharacterMessageInfos(string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT ExistingCharacterInfos FROM Servers WHERE ServerId = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value == null || value is DBNull)
            {
                return [];
            }
            string[] infoStrings = value.ToString().Split(',');
            HashSet<ulong> results = [];
            for (int i = 0; i < infoStrings.Length; i++)
            {
                string infoString = infoStrings[i];
                if (!ulong.TryParse(infoString, out ulong info))
                {
                    continue;
                }
                results.Add(info);
            }
            return [.. results];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            return [];
        }
    }
    internal static async Task<ulong[]> GetServerCharacterMessageInfos(ulong id)
    {
        return await GetServerCharacterMessageInfos(id.ToString());
    }
    private static async Task<bool> SetServerCharacterMessageInfos(string id, string infos)
    {

        if (infos == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$infos", infos);
            command.CommandText = "UPDATE Servers SET ExistingCharacterInfos = $infos WHERE ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetServerCharacterMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        return await SetServerCharacterMessageInfos(id.ToString(), infos.NullableJoin('\t'));
    }
    private static async Task<bool> AddServerCharacterMessageInfo(string id, string info)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$info", info);
            command.CommandText = "UPDATE Servers SET ExistingCharacterInfos = TRIM(CONCAT(ExistingCharacterInfos, ',', $info), ',') WHERE ServerId = $id AND INSTR(ExistingCharacterInfos, $info) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddServerCharacterMessageInfo(ulong id, ulong info)
    {
        return await AddServerCharacterMessageInfo(id.ToString(), info.ToString());
    }
    internal static async Task<bool> AddServerCharacterMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong info in infos)
            {
                success |= await AddServerCharacterMessageInfo(id, info);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveServerCharacterMessageInfo(string id, string info)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$info", info);
            command.CommandText = "UPDATE Servers SET ExistingCharacterInfos = REPLACE(REPLACE(REPLACE(ExistingCharacterInfos, ',' || $info, ''), $info || ',', ''), $info, '') WHERE ServerIdId = $id AND INSTR(ExistingCharacterInfos, $info) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveServerCharacterMessageInfo(ulong id, ulong info)
    {
        return await RemoveServerCharacterMessageInfo(id.ToString(), info.ToString());
    }
    internal static async Task<bool> RemoveServerCharacterMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong info in infos)
            {
                success |= await RemoveServerCharacterMessageInfo(id, info);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> CheckCharacterMessages(ServerInfo info, string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT MessageId, ChannelId FROM CharacterInfos WHERE ServerId = $id LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!ulong.TryParse(reader.GetString(0), out ulong messageId) || !ulong.TryParse(reader.GetString(1), out ulong channelId))
                {
                    continue;
                }
                try
                {
                    await (await (await info.GetServer()).GetChannelAsync(channelId)).GetMessageAsync(messageId);
                }
                catch
                {
                    await RemoveServerCharacterMessageInfo(info.GuildId, messageId);
                    await RemoveCharacterMessageInfo(messageId);
                }
            }
            await reader.CloseAsync();
            return true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return false;
    }
    internal static async Task<bool> CheckCharacterMessages(ServerInfo info, ulong id)
    {
        return await CheckCharacterMessages(info, id.ToString());
    }
    private static async Task<CharacterInfoBuilder> GetCharacterMessageInfo(ServerInfo info, string messageId)
    {
        if (info == null)
        {
            return null;
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$messageId", messageId);
            command.CommandText = "SELECT ChannelId, Character FROM CharacterInfos WHERE MessageId = $messageId LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }
            ulong channelId = (ulong)reader.GetInt64(0);
            if (!ulong.TryParse(messageId, out ulong id))
            {
                return null;
            }
            DiscordMessage message;
            try
            {
                message = await (await (await info.GetServer()).GetChannelAsync(channelId)).GetMessageAsync(id);
            }
            catch
            {
                await RemoveServerCharacterMessageInfo(info.GuildId.ToString(), messageId);
                await RemoveCharacterMessageInfo(messageId);
                return null;
            }
            Character character = await GetAnyCharacter(reader.GetString(1), info.GuildId);
            if (character == null)
            {
                return null;
            }
            await reader.CloseAsync();
            return new(message, character);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return null;
    }
    internal static async Task<CharacterInfoBuilder> GetCharacterMessageInfo(ServerInfo info, ulong messageId)
    {
        return DeBOTCBot.Cache.Set(messageId, await GetCharacterMessageInfo(info, messageId.ToString()));
    }
    private static async Task<bool> SetCharacterMessageInfoData(string id, string messageId, string channelId, string character)
    {
        if (character == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$channel", channelId);
            command.Parameters.AddWithValue("$character", character);
            command.CommandText = "INSERT OR REPLACE INTO CharacterInfos VALUES($id, $message, $channel, $character)";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCharacterMessageInfoData(ulong id, ulong messageId, ulong channelId, string character)
    {
        return await SetCharacterMessageInfoData(id.ToString(), messageId.ToString(), channelId.ToString(), character);
    }
    internal static async Task<bool> SetCharacterMessageInfoData(CharacterInfoBuilder info)
    {
        return await SetCharacterMessageInfoData(info.ServerId, info.Id, info.ChannelId, info.Current.Character);
    }
    private static async Task<bool> SetCharacterMessageInfoCharacter(string messageId, string character)
    {
        if (character == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$character", character);
            command.CommandText = "UPDATE CharacterInfos SET Character = $character WHERE MessageId = $message";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetCharacterMessageInfoCharacter(ulong messageId, string character)
    {
        return await SetCharacterMessageInfoCharacter(messageId.ToString(), character);
    }
    private static async Task<bool> RemoveCharacterMessageInfo(string messageId)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$messageId", messageId);
            command.CommandText = "DELETE FROM CharacterInfos WHERE MessageId = $messageId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveCharacterMessageInfo(ulong messageId)
    {
        return await RemoveCharacterMessageInfo(messageId.ToString());
    }
    internal static async Task<bool> RemoveCharacterMessageInfos(IEnumerable<ulong> messageIds)
    {
        if (messageIds == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong messageId in messageIds)
            {
                success |= await RemoveCharacterMessageInfo(messageId);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<ulong[]> GetServerScriptMessageInfos(string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT ExistingScriptInfos FROM Servers WHERE ServerId = $id LIMIT 1";
            object value = await command.ExecuteScalarAsync();
            if (value == null || value is DBNull)
            {
                return [];
            }
            string[] infoStrings = value.ToString().Split(',');
            HashSet<ulong> results = [];
            for (int i = 0; i < infoStrings.Length; i++)
            {
                string infoString = infoStrings[i];
                if (!ulong.TryParse(infoString, out ulong info))
                {
                    continue;
                }
                results.Add(info);
            }
            return [.. results];
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            return [];
        }
    }
    internal static async Task<ulong[]> GetServerScriptMessageInfos(ulong id)
    {
        return await GetServerScriptMessageInfos(id.ToString());
    }
    private static async Task<bool> SetServerScriptMessageInfos(string id, string infos)
    {

        if (infos == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$infos", infos);
            command.CommandText = "UPDATE Servers SET ExistingScriptInfos = $infos WHERE ServerId = $id";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetServerScriptMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        return await SetServerScriptMessageInfos(id.ToString(), infos.NullableJoin('\t'));
    }
    private static async Task<bool> AddServerScriptMessageInfo(string id, string info)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$info", info);
            command.CommandText = "UPDATE Servers SET ExistingScriptInfos = TRIM(CONCAT(ExistingScriptInfos, ',', $info), ',') WHERE ServerId = $id AND INSTR(ExistingScriptInfos, $info) = 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> AddServerScriptMessageInfo(ulong id, ulong info)
    {
        return await AddServerScriptMessageInfo(id.ToString(), info.ToString());
    }
    internal static async Task<bool> AddServerScriptMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong info in infos)
            {
                success |= await AddServerScriptMessageInfo(id, info);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> RemoveServerScriptMessageInfo(string id, string info)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$info", info);
            command.CommandText = "UPDATE Servers SET ExistingScriptInfos = REPLACE(REPLACE(REPLACE(ExistingScriptInfos, ',' || $info, ''), $info || ',', ''), $info, '') WHERE ServerId = $id AND INSTR(ExistingScriptInfos, $info) > 0";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveServerScriptMessageInfo(ulong id, ulong info)
    {
        return await RemoveServerScriptMessageInfo(id.ToString(), info.ToString());
    }
    internal static async Task<bool> RemoveServerScriptMessageInfos(ulong id, IEnumerable<ulong> infos)
    {
        if (infos == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong info in infos)
            {
                success |= await RemoveServerScriptMessageInfo(id, info);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    private static async Task<bool> CheckScriptMessages(ServerInfo info, string id)
    {
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.CommandText = "SELECT MessageId, ChannelId FROM ScriptInfos WHERE ServerId = $id LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!ulong.TryParse(reader.GetString(0), out ulong messageId) || !ulong.TryParse(reader.GetString(1), out ulong channelId))
                {
                    continue;
                }
                try
                {
                    await (await (await info.GetServer()).GetChannelAsync(channelId)).GetMessageAsync(messageId);
                }
                catch
                {
                    await RemoveServerScriptMessageInfo(info.GuildId, messageId);
                    await RemoveScriptMessageInfo(messageId);
                }
            }
            await reader.CloseAsync();
            return true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return false;
    }
    internal static async Task<bool> CheckScriptMessages(ServerInfo info, ulong id)
    {
        return await CheckScriptMessages(info, id.ToString());
    }
    private static async Task<ScriptInfoBuilder> GetScriptMessageInfo(ServerInfo info, string messageId)
    {
        if (info == null || !ulong.TryParse(messageId, out ulong id))
        {
            return null;
        }
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$messageId", messageId);
            command.CommandText = "SELECT ChannelId, Script FROM ScriptInfos WHERE MessageId = $messageId LIMIT 1";
            using SqliteDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                await reader.CloseAsync();
                return null;
            }
            ulong channelId = (ulong)reader.GetInt64(0);
            DiscordMessage message;
            try
            {
                message = await (await (await info.GetServer()).GetChannelAsync(channelId)).GetMessageAsync(id);
            }
            catch
            {
                await RemoveServerScriptMessageInfo(info.GuildId.ToString(), messageId);
                await RemoveScriptMessageInfo(messageId);
                await reader.CloseAsync();
                return null;
            }
            string[] scriptIds = reader.GetString(1).Split('\t');
            await reader.CloseAsync();
            string scriptName = scriptIds[0];
            ScriptFull script = BOTCData.Scripts.Contains(scriptName) ? await GetScript(scriptName) : await GetCustomScript(info.GuildId, scriptName, scriptIds[1]);
            if (script == null)
            {
                return null;
            }
            return new(message, script);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return null;
    }
    internal static async Task<ScriptInfoBuilder> GetScriptMessageInfo(ServerInfo info, ulong messageId)
    {
        return DeBOTCBot.Cache.Set(messageId, await GetScriptMessageInfo(info, messageId.ToString()));
    }
    private static async Task<bool> SetScriptMessageInfoData(string id, string messageId, string channelId, string scriptId)
    {
        if (scriptId == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$channel", channelId);
            command.Parameters.AddWithValue("$script", scriptId);
            command.CommandText = "INSERT OR REPLACE INTO ScriptInfos VALUES($id, $message, $channel, $script)";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetScriptMessageInfoData(ulong id, ulong messageId, ulong channelId, string scriptName, string scriptAuthor)
    {
        return await SetScriptMessageInfoData(id.ToString(), messageId.ToString(), channelId.ToString(), string.Join('\t', scriptName, scriptAuthor));
    }
    internal static async Task<bool> SetScriptMessageInfoData(ulong id, ulong messageId, ulong channelId, string scriptId)
    {
        return await SetScriptMessageInfoData(id.ToString(), messageId.ToString(), channelId.ToString(), scriptId);
    }
    internal static async Task<bool> SetScriptMessageInfoData(ScriptInfoBuilder info)
    {
        ScriptFull json = await GetAnyScript(info.Script, info.ServerId, info.Author);
        CustomScriptData custom = json.CustomScript;
        if (custom == null)
        {
            return await SetScriptMessageInfoData(info.ServerId, info.Id, info.ChannelId, json.Script.Name);
        }
        return await SetScriptMessageInfoData(info.ServerId, info.Id, info.ChannelId, custom.Name, custom.Author);
    }
    private static async Task<bool> SetScriptMessageInfoScript(string messageId, string script)
    {
        if (script == null)
        {
            return false;
        }
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$message", messageId);
            command.Parameters.AddWithValue("$script", script);
            command.CommandText = "UPDATE ScriptInfos SET Script = $script WHERE MessageId = $message";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> SetScriptMessageInfoScript(ulong messageId, string script)
    {
        return await SetScriptMessageInfoScript(messageId.ToString(), script);
    }
    private static async Task<bool> RemoveScriptMessageInfo(string messageId)
    {
        bool success = false;
        try
        {
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$messageId", messageId);
            command.CommandText = "DELETE FROM ScriptInfos WHERE MessageId = $messageId";
            success = await command.ExecuteNonQueryAsync() > 0;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return success;
    }
    internal static async Task<bool> RemoveScriptMessageInfo(ulong messageId)
    {
        return await RemoveScriptMessageInfo(messageId.ToString());
    }
    internal static async Task<bool> RemoveScriptMessageInfos(IEnumerable<ulong> messageIds)
    {
        if (messageIds == null)
        {
            return false;
        }
        bool success = false;
        using SqliteTransaction transaction = Connection.BeginTransaction();
        try
        {
            foreach (ulong messageId in messageIds)
            {
                success |= await RemoveScriptMessageInfo(messageId);
            }
            await transaction.CommitAsync();
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
            await transaction.RollbackAsync();
            success = false;
        }
        finally
        {
            await transaction.DisposeAsync();
        }
        return success;
    }
    internal static async Task<bool> RestoreBackup(int target)
    {
        if (target >= BackupLimit)
        {
            return false;
        }
        try
        {
            Dictionary<int, DateTime> existingBackups = GetBackups();
            if (!existingBackups.TryGetValue(target, out DateTime lastEdited))
            {
                return false;
            }
            await Connection.CloseAsync();
            File.Copy($"{SQLSource}{target}.db", $"{SQLSource}.db", true);
            await StartConnection();
            return true;
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return false;
    }
    internal static async Task<bool> CreateBackup()
    {
        bool result = false;
        try
        {
            Dictionary<int, DateTime> existingBackups = GetBackups();
            int[] ordered = [..existingBackups.Keys];
            Array.Sort(ordered);
            for (int i = ordered.Length - 1; i >= 0; i--)
            {
                int backupId = ordered[i];
                string backupPath = $"{SQLSource}{backupId}.db";
                if (backupId >= BackupLimit)
                {
                    File.Delete(backupPath);
                    continue;
                }
                File.Move(backupPath, $"{SQLSource}{backupId + 1}.db");
            }
            using SqliteCommand command = Connection.CreateCommand();
            command.Parameters.AddWithValue("$path", Path.GetFullPath($"{SQLSource}1.db"));
            command.CommandText = $"VACUUM main INTO $path";
            result = await command.ExecuteNonQueryAsync() > 0;
            DeBOTCBot.Logger.LogInformation("Backed up database!");
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong!");
        }
        return result;
    }
    internal static Dictionary<int, DateTime> GetBackups()
    {
        Dictionary<int, DateTime> backups = [];
        FileInfo[] backupFiles = new DirectoryInfo(AppContext.BaseDirectory).GetFiles(SQLSource + "*.db");
        for (int i = 0; i < backupFiles.Length; i++)
        {
            FileInfo file = backupFiles[i];
            int backupId = (int)char.GetNumericValue(file.Name.Split('.')[0][^1]);
            if (backupId < 0)
            {
                continue;
            }
            backups.Add(backupId, file.LastWriteTimeUtc);
        }
        return backups;
    }
}