using AngleSharp;
using AngleSharp.Html;
using AngleSharp.Html.Parser;
using DeBOTCBot.Game;
using DSharpPlus.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace DeBOTCBot.Utilities;
internal static class DeBUtils
{
    internal const string Vowels = "aeiouAEIOU";
    internal static DiscordColor Script { get; } = new(0xA16FAA);
    internal static DiscordColor Good { get; } = new(0x009FD0);
    internal static DiscordColor Evil { get; } = new(0x900F10);
    internal static DiscordColor Traveller { get; } = new(0xCC00FF);
    internal static DiscordColor Fabled { get; } = new(0xD0A000);
    internal static DiscordColor Loric { get; } = new(0x7FBF30);
    internal static JsonSerializerOptions SerializerOptions { get; } = CreateJsonSerializerOptions();
    internal static MemoryCacheEntryOptions NonEphemeralOptions { get; } = CreateDefaultCacheEntryOptions(false);
    internal static MemoryCacheEntryOptions EphemeralOptions { get; } = CreateDefaultCacheEntryOptions(true);
    internal static IMarkupFormatter DefaultFormatter { get; } = new PrettyMarkupFormatter() { Indentation = "\t", NewLine = "\n" };
    internal static HtmlParser DefaultParser { get; } = new();
    internal static Dictionary<TKey, TValue> Merge<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, params Dictionary<TKey, TValue>[] toMerge)
    {
        dictionary ??= [];
        IEnumerable<KeyValuePair<TKey, TValue>> dictBuilder = dictionary;
        for (int i = 0; i < toMerge.Length; i++)
        {
            dictBuilder = dictBuilder.Concat(toMerge[i]);
        }
        return dictBuilder.ToDictionary();
    }
    internal static bool VowelStart(this string toCheck)
    {
        return Vowels.Contains(toCheck.FirstOrDefault());
    }
    internal static bool VowelStart(this string toCheck, out string aOrAn, bool capsStart = false, bool allCaps = false)
    {
        bool result = VowelStart(toCheck);
        aOrAn = capsStart || allCaps ? "A" : "a";
        if (!result)
        {
            return false;
        }
        aOrAn += allCaps ? 'N' : 'n';
        return result;
    }
    internal static Dictionary<T1, T2> TupleEnumerableToDict<T1, T2>(this IEnumerable<(T1, T2)> tuples)
    {
        return tuples.Select((x) => new KeyValuePair<T1, T2>(x.Item1, x.Item2)).ToDictionary();
    }
    internal static string ValidFileName(this string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        StringBuilder builder = new(name);
        for (int i = 0; i < builder.Length; i++)
        {
            if (!invalid.Contains(builder[i]))
            {
                continue;
            }
            builder.Remove(i, 1);
            i--;
        }
        return builder.ToString();
    }
    internal static bool LengthWithin<T>(this IEnumerable<T> value, int max, int min = 0)
    {
        if (value == null)
        {
            return false;
        }
        int count = value.Count();
        return count > min && count <= max;
    }
    internal static IEnumerable<T> NullIfEmpty<T>(this IEnumerable<T> array)
    {
        if (array is null || !array.Any())
        {
            array = null;
        }
        return array;
    }
    internal static string NullIfEmpty(this string array)
    {
        if (array is null || array.Length == 0)
        {
            array = null;
        }
        return array;
    }
    internal static string Truncate(this string value, int max)
    {
        if (value == null)
        {
            return value;
        }
        return new string([..Truncate(array: value, max)]);
    }
    internal static IEnumerable<T> Trim<T>(this IEnumerable<T> array)
    {
        if (array == null)
        {
            return null;
        }
        return array.Where((x) => x != null).NullIfEmpty();
    }
    internal static IEnumerable<T> Truncate<T>(this IEnumerable<T> array, int max)
    {
        if (array == null)
        {
            return array;
        }
        int length = array.Count();
        if (length <= max)
        {
            return array;
        }
        return array.SkipLast(length - max);
    }
    internal static T1 Truncate<T1, T2>(this T1 array, int max) where T1 : IEnumerable<T2>
    {
        return (T1)Truncate(array, max);
    }
    internal static JsonElement? GetPropertyOrNull(this JsonElement element, string id)
    {
        try
        {
            return element.GetProperty(id);
        }
        catch
        {
            return null;
        }
    }
    internal static string GetPropertyString(this JsonElement element, string id)
    {
        return element.GetPropertyOrNull(id)?.GetString();
    }
    internal static int GetPropertyInt(this JsonElement element, string id)
    {
        JsonElement? property = element.GetPropertyOrNull(id);
        return property.HasValue ? property.Value.GetInt32() : -1;
    }
    internal static bool GetPropertyBool(this JsonElement element, string id)
    {
        JsonElement? property = element.GetPropertyOrNull(id);
        return property.HasValue && property.Value.GetBoolean();
    }
    internal static string[] GetPropertyStringArray(this JsonElement element, string id)
    {
        JsonElement? property = element.GetPropertyOrNull(id);
        if (!property.HasValue)
        {
            return null;
        }
        return [.. property.Value.EnumerateArray().Select((x) => x.GetString())];
    }
    //(Generic) Get value of tuple at an index, treating the tuple as a list
    internal static T Value<T>(this ITuple tuple, int index)
    {
        if (index < 0 || index >= tuple.Length)
        {
            throw new IndexOutOfRangeException("Tuple index (" + index + ") must be a value above or equal to 0 and below the size of the tuple (" + tuple.Length + ")!");
        }
        Type type = typeof(T);
        if (tuple[index].GetType() != type)
        {
            throw new InvalidCastException("Tuple value at index: \"" + index + "\" is not of the generic type \"" + type + "\"!");
        }
        return (T)tuple[index];
    }
    //(Non-Generic) Get value of tuple at an index, treating the tuple as a list
    internal static object Value(this ITuple tuple, int index)
    {
        if (index < 0 || index >= tuple.Length)
        {
            throw new IndexOutOfRangeException("Tuple index (" + index + ") must be a value above or equal to 0 and below the size of the tuple (" + tuple.Length + ")!");
        }
        return tuple[index];
    }
    //Return a random value from a given IEnumerable
    internal static T Random<T>(this IEnumerable<T> enumerable)
    {
        if (enumerable == null || !enumerable.Any())
        {
            return default;
        }
        return enumerable.ElementAt(System.Random.Shared.Next(0, enumerable.Count()));
    }
    //Check if strings are "similar" to one another (Removes apostrophes, replaces ampersand with "and", removes spaces, sets to lowercase)
    internal static bool AreSimilar(this string[] strings)
    {
        if (strings == null || (strings != null && strings.Length == 0))
        {
            return false;
        }
        string[] newArray = new string[strings.Length];
        for (int i = 0; i < strings.Length; i++)
        {
            newArray[i] = strings[i].Replace("\'", string.Empty).Replace("&", "and").Replace(" ", string.Empty).ToLower();
        }
        return newArray.Distinct().Count() == 1;
    }
    internal static bool AreSimilar(this string first, params string[] others)
    {
        if (others == null || others.Length == 0)
        {
            return false;
        }
        return AreSimilar([.. others.Append(first)]);
    }
    //Add or subtract to/from a given index, wrapping around to 0 if the new index reaches a given count (default add)
    internal static int Iterate(this int value, int count, bool clock = true)
    {
        value += clock ? 1 : -1;
        if (value < 0)
        {
            value = count - 1;
        }
        else if (value >= count)
        {
            value = 0;
        }
        return value;
    }
    //Get a version of the string with certain character types removed
    internal static string GetSimilar(this string input)
    {
        StringBuilder stringBuilder = new();
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (char.IsPunctuation(c) || char.IsSymbol(c) || char.IsSeparator(c) || char.IsWhiteSpace(c))
            {
                continue;
            }
            stringBuilder.Append(char.ToLower(c));
        }
        return stringBuilder.ToString();
    }
    internal static string GetPlaceString(this int place)
    {
        string asString = place.ToString();
        if (asString.Length >= 2 && asString[^2] == '1')
        {
            return asString + "th";
        }
        return asString + (asString[^1] switch
        {
            '1' => "st",
            '2' => "nd",
            '3' => "rd",
            _ => "th"
        });
    }
    internal static string SpaceCaps(this string input)
    {
        StringBuilder builder = new(input);
        char lastChar = builder[0];
        for (int i = 1; i < builder.Length; i++)
        {
            char thisChar = builder[i];
            if ((char.IsUpper(thisChar) || char.IsDigit(thisChar)) && char.IsLower(lastChar))
            {
                builder.Insert(i, ' ');
            }
            lastChar = thisChar;
        }
        return builder.ToString();
    }
    internal static string CapsFirst(this string input)
    {
        if (char.IsUpper(input[0]))
        {
            return input;
        }
        char[] charArray = input.ToCharArray();
        charArray[0] = char.ToUpper(input[0]);
        return new(charArray);
    }
    internal static bool IsAlphanumeric(this string input)
    {
        for (int i = 0; i < input.Length; i++)
        {
            if (char.IsAsciiLetterOrDigit(input[i]))
            {
                continue;
            }
            return false;
        }
        return true;
    }
    internal static Alignment DefaultAlignment(this Team team)
    {
        return team switch
        {
            Team.Townsfolk => Alignment.Good,
            Team.Outsider => Alignment.Good,
            Team.Minion => Alignment.Evil,
            Team.Demon => Alignment.Evil,
            Team.Traveller => Alignment.Good | Alignment.Evil,
            _ => Alignment.None
        };
    }
    internal static int GetImageIndex(this Team team, Alignment alignment)
    {
        if (alignment == Alignment.None)
        {
            return 0;
        }
        Alignment defaultAlignment = team.DefaultAlignment();
        if (alignment == defaultAlignment)
        {
            return 0;
        }
        return defaultAlignment == Alignment.Either ? (int)alignment : 1;
    }
    internal static bool CanBe(this Team team, Alignment alignment)
    {
        return alignment switch
        {
            Alignment.None => team >= Team.Fabled,
            Alignment.Either => team == Team.Traveller,
            _ => team <= Team.Traveller
        };
    }
    internal static DiscordColor GetTeamColour(this Team team)
    {
        return team switch
        {
            Team.Townsfolk => Good,
            Team.Outsider => Good,
            Team.Minion => Evil,
            Team.Demon => Evil,
            Team.Traveller => Traveller,
            Team.Fabled => Fabled,
            Team.Loric => Loric,
            _ => DiscordColor.None
        };
    }
    internal static Uri GetGenericIconUrl(this Team team, Alignment alignment = Alignment.None, bool relative = true)
    {
        StringBuilder builder = new StringBuilder().Append("characters/generic/").Append(team.ToString().ToLower());
        if (alignment == Alignment.Good)
        {
            builder.Append("_g");
        }
        else if (alignment == Alignment.Evil)
        {
            builder.Append("_e");
        }
        if (!relative)
        {
            builder.Insert(0, DeBOTCBot.ContentHTTP.BaseAddress.ToString());
        }
        return UriCreate(builder.Append(".webp").ToString(), relative ? UriKind.Relative : UriKind.Absolute);
    }
    internal static DiscordColor GetAlignmentColour(this Alignment alignment, Team? teamFallback = null)
    {
        return alignment switch
        {
            Alignment.Good => Good,
            Alignment.Evil => Evil,
            Alignment.Either => Traveller,
            _ => teamFallback.HasValue ? teamFallback.Value.GetTeamColour() : DiscordColor.None
        };
    }
    internal static Uri UriCreate(string uriString, UriKind uriKind = UriKind.Absolute)
    {
        Uri.TryCreate(uriString, uriKind, out Uri uri);
        return uri;
    }
    internal static HttpRequestMessage DefaultRequest(string uriString)
    {
        HttpRequestMessage request = new(HttpMethod.Get, uriString) { Version = HttpVersion.Version11 };
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,application/json;q=0.8,*/*;q=0.7");
        return request;
    }
    internal static HttpRequestMessage DefaultRequest(Uri uri)
    {
        HttpRequestMessage request = new(HttpMethod.Get, uri) { Version = HttpVersion.Version11 };
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/135.0.0.0 Safari/537.36");
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,application/json;q=0.8,*/*;q=0.7");
        return request;
    }
    internal static async Task<HttpResponseMessage> HTTPResponse(this HttpClient httpclient, string requestUri, bool absolute = false)
    {
        using HttpRequestMessage request = DefaultRequest(absolute ? requestUri : (httpclient.BaseAddress?.AbsoluteUri ?? string.Empty) + requestUri.Trim('/'));
        return await httpclient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }
    internal static async Task<HttpResponseMessage> HTTPResponse(this HttpClient httpclient, Uri requestUri)
    {
        using HttpRequestMessage request = DefaultRequest(requestUri);
        return await httpclient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }
    internal static T? EnumParseNullable<T>(string value, bool ignoreCase = false) where T : struct, Enum
    {
        if (Enum.TryParse(value, ignoreCase, out T result))
        {
            return result;
        }
        return null;
    }
    internal static string NullableJoin<T>(this IEnumerable<T> enumerable, char separator)
    {
        if (enumerable == null)
        {
            return null;
        }
        return string.Join(separator, enumerable);
    }
    internal static string NullableJoin<T>(this IEnumerable<T> enumerable, string separator)
    {
        if (enumerable == null)
        {
            return null;
        }
        return string.Join(separator, enumerable);
    }
    internal static MemoryCacheEntryOptions CreateDefaultCacheEntryOptions(bool doEphemeral)
    {
        MemoryCacheEntryOptions disposableOptions = new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
        };
        disposableOptions.PostEvictionCallbacks.Add(new PostEvictionCallbackRegistration()
        {
            EvictionCallback = (x, y, z, w) =>
            {
                if (y is IAsyncDisposable asyncDisposable)
                {
                    Task.Run(() => asyncDisposable.DisposeAsync());
                }
                else if (y is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        });
        if (doEphemeral)
        {
            return disposableOptions.SetSlidingExpiration(TimeSpan.FromMinutes(15));
        }
        return disposableOptions;
    }
    internal static JsonSerializerOptions CreateJsonSerializerOptions()
    {
        JsonSerializerOptions serializerOptions = new() { PropertyNameCaseInsensitive = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        serializerOptions.Converters.Add(new ScriptPartConverter());
        serializerOptions.Converters.Add(new ScriptDataConverter());
        serializerOptions.Converters.Add(new CustomScriptDataConverter());
        serializerOptions.Converters.Add(new CharacterConverter());
        serializerOptions.Converters.Add(new JinxConverter());
        serializerOptions.Converters.Add(new CharacterIntegrationConverter());
        serializerOptions.Converters.Add(new ScriptFullConverter());
        return serializerOptions;
    }
    internal static string ScriptCacheId(ulong serverId, string name, string author = null)
    {
        return ScriptCacheId(serverId.ToString(), name, author);
    }
    internal static string ScriptCacheId(string serverId, string name, string author = null)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return string.Join('\t', serverId, name);
        }
        return string.Join('\t', serverId, name, author);
    }
    internal static void LogDebug(ILogger logger, string message, params object[] args)
    {
        #if DEBUG
            LoggerExtensions.LogDebug(logger, message, args);
        #endif
    }
    internal static bool TryGetValue<TKey, TValue, TCast>(this IReadOnlyDictionary<TKey, TValue> values, TKey key, out TCast modal) where TCast : TValue
    {
        if (values.TryGetValue(key, out TValue raw) && raw is TCast cast)
        {
            modal = cast;
            return true;
        }
        modal = default;
        return false;
    }
    internal static bool TryGetValue<TKey, TValue, TCast>(this IDictionary<TKey, TValue> values, TKey key, out TCast modal) where TCast : TValue
    {
        if (values.TryGetValue(key, out TValue raw) && raw is TCast cast)
        {
            modal = cast;
            return true;
        }
        modal = default;
        return false;
    }
    internal static bool IsValidNightOrderEntry(this string entry, bool first, ICollection<string> optionalIds = null)
    {
        return entry switch
        {
            "dusk" => true,
            "minioninfo" => first,
            "demoninfo" => first,
            "dawn" => true,
            _ => optionalIds?.Contains(entry) ?? false
        };
    }
    internal static string NightOrderEntryString(this string entry)
    {
        return entry switch
        {
            "dusk" => "Dusk",
            "minioninfo" => "Minion Info",
            "demoninfo" => "Demon Info",
            "dawn" => "Dawn",
            _ => entry
        };
    }
}
public class ScriptFullConverter : JsonConverter<ScriptFull>
{
    public override ScriptFull Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        ScriptData scriptData = null;
        List<string> vanilla = [];
        List<Character> custom = [];
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndArray || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                int thisStartDepth = reader.CurrentDepth;
                string id = null;
                string name = null;
                Team? team = null;
                string ability = null;
                string edition = null;
                Uri[] image = null;
                string flavor = null;
                int firstNightCharacter = -1;
                string firstNightReminder = null;
                int otherNightCharacter = -1;
                string otherNightReminder = null;
                string[] reminders = null;
                string[] remindersGlobal = null;
                bool setup = false;
                Jinx[] jinxes = null;
                CharacterIntegration[] special = null;
                string author = null;
                bool hideTitle = false;
                Uri background = null;
                Uri logo = null;
                Uri almanac = null;
                string[] bootlegger = null;
                string[] firstNightScript = null;
                string[] otherNightScript = null;
                while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != thisStartDepth))
                {
                    if (reader.TokenType != JsonTokenType.PropertyName)
                    {
                        continue;
                    }
                    string property = reader.GetString();
                    if (string.Compare(property, "id", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        id = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "name", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        name = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "team", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        team = DeBUtils.EnumParseNullable<Team>(reader.GetString(), true);
                        continue;
                    }
                    if (string.Compare(property, "ability", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        ability = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "edition", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        edition = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "image", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        if (reader.TokenType == JsonTokenType.StartArray)
                        {
                            reader.Read();
                            List<Uri> tempList = [];
                            while (reader.TokenType != JsonTokenType.EndArray)
                            {
                                tempList.Add(DeBUtils.UriCreate(reader.GetString()));
                                reader.Read();
                            }
                            image = tempList.NullIfEmpty()?.ToArray();
                            continue;
                        }
                        image = [DeBUtils.UriCreate(reader.GetString())];
                        continue;
                    }
                    if (string.Compare(property, "flavor", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        flavor = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "firstNight", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        firstNightCharacter = reader.GetInt32();
                        continue;
                    }
                    if (string.Compare(property, "firstNightReminder", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        firstNightReminder = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "otherNight", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        otherNightCharacter = reader.GetInt32();
                        continue;
                    }
                    if (string.Compare(property, "otherNightReminder", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        otherNightReminder = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "reminders", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<string> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            tempList.Add(reader.GetString());
                            reader.Read();
                        }
                        reminders = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                    if (string.Compare(property, "remindersGlobal", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<string> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            tempList.Add(reader.GetString());
                            reader.Read();
                        }
                        remindersGlobal = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                    if (string.Compare(property, "setup", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        setup = reader.GetBoolean();
                        continue;
                    }
                    if (string.Compare(property, "jinxes", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<Jinx> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            reader.Read();
                            string jinxId = null;
                            string jinxReason = null;
                            while (reader.TokenType != JsonTokenType.EndObject)
                            {
                                if (reader.TokenType != JsonTokenType.PropertyName)
                                {
                                    reader.Read();
                                    continue;
                                }
                                string specialProperty = reader.GetString();
                                if (string.Compare(specialProperty, "id", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    jinxId = reader.GetString();
                                }
                                else if (string.Compare(specialProperty, "reason", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    jinxReason = reader.GetString();
                                }
                                reader.Read();
                            }
                            tempList.Add(new Jinx(jinxId, jinxReason));
                            reader.Read();
                        }
                        jinxes = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                    if (string.Compare(property, "special", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<CharacterIntegration> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            reader.Read();
                            string specialType = null;
                            string specialName = null;
                            object specialValue = null;
                            string specialTime = null;
                            string specialGlobal = null;
                            while (reader.TokenType != JsonTokenType.EndObject)
                            {
                                if (reader.TokenType != JsonTokenType.PropertyName)
                                {
                                    reader.Read();
                                    continue;
                                }
                                string specialProperty = reader.GetString();
                                if (string.Compare(specialProperty, "type", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    specialType = reader.GetString();
                                }
                                else if (string.Compare(specialProperty, "name", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    specialName = reader.GetString();
                                }
                                else if (string.Compare(specialProperty, "value", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    if (reader.TokenType == JsonTokenType.Number)
                                    {
                                        specialValue = reader.GetInt32();
                                    }
                                    else
                                    {
                                        specialValue = reader.GetString();
                                    }
                                }
                                else if (string.Compare(specialProperty, "time", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    specialTime = reader.GetString();
                                }
                                else if (string.Compare(specialProperty, "global", options.PropertyNameCaseInsensitive) == 0)
                                {
                                    reader.Read();
                                    specialGlobal = reader.GetString();
                                }
                                reader.Read();
                            }
                            tempList.Add(new CharacterIntegration(specialName, specialType, specialValue, specialTime, specialGlobal));
                            reader.Read();
                        }
                        special = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                    if (string.Compare(property, "author", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        author = reader.GetString();
                        continue;
                    }
                    if (string.Compare(property, "logo", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        logo = DeBUtils.UriCreate(reader.GetString());
                        continue;
                    }
                    if (string.Compare(property, "hideTitle", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        hideTitle = reader.GetBoolean();
                        continue;
                    }
                    if (string.Compare(property, "background", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        background = DeBUtils.UriCreate(reader.GetString());
                        continue;
                    }
                    if (string.Compare(property, "almanac", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        almanac = DeBUtils.UriCreate(reader.GetString());
                        continue;
                    }
                    if (string.Compare(property, "bootlegger", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<string> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            tempList.Add(reader.GetString());
                            reader.Read();
                        }
                        bootlegger = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                    if (string.Compare(property, "firstNight", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<string> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            tempList.Add(reader.GetString());
                            reader.Read();
                        }
                        firstNightScript = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                    if (string.Compare(property, "otherNight", options.PropertyNameCaseInsensitive) == 0)
                    {
                        reader.Read();
                        reader.Read();
                        List<string> tempList = [];
                        while (reader.TokenType != JsonTokenType.EndArray)
                        {
                            tempList.Add(reader.GetString());
                            reader.Read();
                        }
                        otherNightScript = tempList.NullIfEmpty()?.ToArray();
                        continue;
                    }
                }
                if (id == null)
                {
                    continue;
                }
                if (team != null)
                {
                    custom.Add(new(id, name, team.Value, ability, edition, image, flavor, firstNightCharacter, firstNightReminder, otherNightCharacter, otherNightReminder, reminders, remindersGlobal, setup, jinxes, special));
                    continue;
                }
                if (id == "_meta")
                {
                    if (scriptData != null)
                    {
                        continue;
                    }
                    scriptData = new CustomScriptData(name, author, logo, hideTitle, background, almanac, bootlegger, firstNightScript, otherNightScript);
                    continue;
                }
                if (name != null)
                {
                    if (scriptData != null)
                    {
                        continue;
                    }
                    scriptData = new(id, name, logo, almanac);
                    continue;
                }
                vanilla.Add(id);
            }
            else if (reader.TokenType == JsonTokenType.String)
            {
                vanilla.Add(reader.GetString());
            }
        }
        return new ScriptFull(scriptData, vanilla, custom);
    }
    public override void Write(Utf8JsonWriter writer, ScriptFull value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (!value.IsValid)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartArray();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            if (value.Script != null || !ignoreNull)
            {
                if (value.Script.IsCustom)
                {
                    JsonSerializer.Serialize(writer, value.CustomScript, options);
                }
                else
                {
                    JsonSerializer.Serialize(writer, value.Script, options);
                }
            }
            if (value.VanillaCharacters != null || !ignoreNull)
            {
                for (int i = 0; i < value.VanillaCharacters.Count; i++)
                {
                    string character = value.VanillaCharacters[i];
                    if (character == null && ignoreNull)
                    {
                        continue;
                    }
                    writer.WriteStringValue(character);
                }
            }
            if (value.CustomCharacters != null || !ignoreNull)
            {
                for (int i = 0; i < value.CustomCharacters.Count; i++)
                {
                    Character character = value.CustomCharacters[i];
                    if (character == null && ignoreNull)
                    {
                        continue;
                    }
                    JsonSerializer.Serialize(writer, character, options);
                }
            }
        }
        writer.WriteEndArray();
    }
}
public class ScriptPartConverter : JsonConverter<ScriptPart>
{
    public override ScriptPart Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string id = null;
        string name = null;
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }
            string property = reader.GetString();
            if (string.Compare(property, "id", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                id = reader.GetString();
                continue;
            }
            if (string.Compare(property, "name", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                name = reader.GetString();
                continue;
            }
        }
        return new ScriptPart(id, name);
    }
    public override void Write(Utf8JsonWriter writer, ScriptPart value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (value == null || value.Empty)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            if (value.Id != null || !ignoreNull)
            {
                if (value.Id == null)
                {
                    writer.WriteNull("id");
                }
                else
                {
                    writer.WriteString("id", value.Id);
                }
            }
            if (value.Name != null || !ignoreNull)
            {
                if (value.Name == null)
                {
                    writer.WriteNull("name");
                }
                else
                {
                    writer.WriteString("name", value.Name);
                }
            }
        }
        writer.WriteEndObject();
    }
}
public class ScriptDataConverter : JsonConverter<ScriptData>
{
    public override ScriptData Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string id = null;
        string name = null;
        string logo = null;
        string almanac = null;
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }
            string property = reader.GetString();
            if (string.Compare(property, "id", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                id = reader.GetString();
                continue;
            }
            if (string.Compare(property, "name", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                name = reader.GetString();
                continue;
            }
            if (string.Compare(property, "logo", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                logo = reader.GetString();
                continue;
            }
            if (string.Compare(property, "almanac", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                almanac = reader.GetString();
                continue;
            }
        }
        return new ScriptData(id, name, logo, almanac);
    }
    public override void Write(Utf8JsonWriter writer, ScriptData value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (value == null || value.Empty)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            if (value.Id != null || !ignoreNull)
            {
                if (value.Id == null)
                {
                    writer.WriteNull("id");
                }
                else
                {
                    writer.WriteString("id", value.Id);
                }
            }
            if (value.Name != null || !ignoreNull)
            {
                if (value.Name == null)
                {
                    writer.WriteNull("name");
                }
                else
                {
                    writer.WriteString("name", value.Name);
                }
            }
            if (value.Logo != null || !ignoreNull)
            {
                if (value.Logo == null || value.Logo.AbsoluteUri == null)
                {
                    writer.WriteNull("logo");
                }
                else
                {
                    writer.WriteString("logo", value.Logo.AbsoluteUri);
                }
            }
            if (value.Almanac != null || !ignoreNull)
            {
                if (value.Almanac == null || value.Almanac.AbsoluteUri == null)
                {
                    writer.WriteNull("almanac");
                }
                else
                {
                    writer.WriteString("almanac", value.Almanac.AbsoluteUri);
                }
            }
        }
        writer.WriteEndObject();
    }
}
public class CustomScriptDataConverter : JsonConverter<CustomScriptData>
{
    public override CustomScriptData Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string name = null;
        string author = null;
        bool hideTitle = false;
        string background = null;
        string logo = null;
        string almanac = null;
        string[] bootlegger = null;
        string[] firstNight = null;
        string[] otherNight = null;
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }
            string property = reader.GetString();
            if (string.Compare(property, "name", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                name = reader.GetString();
                continue;
            }
            if (string.Compare(property, "author", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                author = reader.GetString();
                continue;
            }
            if (string.Compare(property, "logo", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                logo = reader.GetString();
                continue;
            }
            if (string.Compare(property, "hideTitle", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                hideTitle = reader.GetBoolean();
                continue;
            }
            if (string.Compare(property, "background", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                background = reader.GetString();
                continue;
            }
            if (string.Compare(property, "almanac", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                almanac = reader.GetString();
                continue;
            }
            if (string.Compare(property, "bootlegger", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reader.Read();
                List<string> tempList = [];
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    tempList.Add(reader.GetString());
                    reader.Read();
                }
                bootlegger = tempList.NullIfEmpty()?.ToArray();
                continue;
            }
            if (string.Compare(property, "firstNight", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reader.Read();
                List<string> tempList = [];
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    tempList.Add(reader.GetString());
                    reader.Read();
                }
                firstNight = tempList.NullIfEmpty()?.ToArray();
                continue;
            }
            if (string.Compare(property, "otherNight", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reader.Read();
                List<string> tempList = [];
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    tempList.Add(reader.GetString());
                    reader.Read();
                }
                otherNight = tempList.NullIfEmpty()?.ToArray();
                continue;
            }
        }
        return new CustomScriptData(name, author, logo, hideTitle, background, almanac, bootlegger, firstNight, otherNight);
    }
    public override void Write(Utf8JsonWriter writer, CustomScriptData value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (value == null || value.Empty)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            if (value.Id != null || !ignoreNull)
            {
                if (value.Id == null)
                {
                    writer.WriteNull("id");
                }
                else
                {
                    writer.WriteString("id", value.Id);
                }
            }
            if (value.Name != null || !ignoreNull)
            {
                if (value.Name == null)
                {
                    writer.WriteNull("name");
                }
                else
                {
                    writer.WriteString("name", value.Name);
                }
            }
            if (value.Logo != null || !ignoreNull)
            {
                if (value.Logo == null || value.Logo.AbsoluteUri == null)
                {
                    writer.WriteNull("logo");
                }
                else
                {
                    writer.WriteString("logo", value.Logo.AbsoluteUri);
                }
            }
            if (value.Almanac != null || !ignoreNull)
            {
                if (value.Almanac == null || value.Almanac.AbsoluteUri == null)
                {
                    writer.WriteNull("almanac");
                }
                else
                {
                    writer.WriteString("almanac", value.Almanac.AbsoluteUri);
                }
            }
            if (value.Author != null || !ignoreNull)
            {
                if (value.Author == null)
                {
                    writer.WriteNull("author");
                }
                else
                {
                    writer.WriteString("author", value.Author);
                }
            }
            writer.WriteBoolean("hideTitle", value.HideTitle);
            if (value.Background != null || !ignoreNull)
            {
                if (value.Background == null || value.Background.AbsoluteUri == null)
                {
                    writer.WriteNull("background");
                }
                else
                {
                    writer.WriteString("background", value.Background.AbsoluteUri);
                }
            }
            string[] bootlegger = value.Bootlegger;
            if (bootlegger != null || !ignoreNull)
            {
                if (bootlegger == null)
                {
                    writer.WriteNull("bootlegger");
                }
                else
                {
                    writer.WriteStartArray("bootlegger");
                    for (int i = 0; i < bootlegger.Length; i++)
                    {
                        string entry = bootlegger[i];
                        if (entry == null && ignoreNull)
                        {
                            continue;
                        }
                        writer.WriteStringValue(entry);
                    }
                    writer.WriteEndArray();
                }
            }
            string[] firstNight = value.FirstNight;
            if (firstNight != null || !ignoreNull)
            {
                if (firstNight == null)
                {
                    writer.WriteNull("firstNight");
                }
                else
                {
                    writer.WriteStartArray("firstNight");
                    for (int i = 0; i < firstNight.Length; i++)
                    {
                        string entry = firstNight[i];
                        if (entry == null && ignoreNull)
                        {
                            continue;
                        }
                        writer.WriteStringValue(entry);
                    }
                    writer.WriteEndArray();
                }
            }
            string[] otherNight = value.OtherNight;
            if (otherNight != null || !ignoreNull)
            {
                if (otherNight == null)
                {
                    writer.WriteNull("otherNight");
                }
                else
                {
                    writer.WriteStartArray("otherNight");
                    for (int i = 0; i < otherNight.Length; i++)
                    {
                        string entry = otherNight[i];
                        if (entry == null && ignoreNull)
                        {
                            continue;
                        }
                        writer.WriteStringValue(entry);
                    }
                    writer.WriteEndArray();
                }
            }
        }
        writer.WriteEndObject();
    }
}
public class CharacterConverter : JsonConverter<Character>
{
    public override Character Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string id = null;
        string name = null;
        string team = null;
        string ability = null;
        string edition = null;
        string flavor = null;
        int firstNight = -1;
        string firstNightReminder = null;
        int otherNight = -1;
        string otherNightReminder = null;
        string[] reminders = null;
        string[] remindersGlobal = null;
        bool setup = false;
        CharacterIntegration[] special = null;
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }
            string property = reader.GetString();
            if (string.Compare(property, "id", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                id = reader.GetString();
                continue;
            }
            if (string.Compare(property, "name", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                name = reader.GetString();
                continue;
            }
            if (string.Compare(property, "team", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                team = reader.GetString();
                continue;
            }
            if (string.Compare(property, "ability", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                ability = reader.GetString();
                continue;
            }
            if (string.Compare(property, "edition", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                edition = reader.GetString();
                continue;
            }
            if (string.Compare(property, "flavor", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                flavor = reader.GetString();
                continue;
            }
            if (string.Compare(property, "firstNight", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                firstNight = reader.GetInt32();
                continue;
            }
            if (string.Compare(property, "firstNightReminder", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                firstNightReminder = reader.GetString();
                continue;
            }
            if (string.Compare(property, "otherNight", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                otherNight = reader.GetInt32();
                continue;
            }
            if (string.Compare(property, "otherNightReminder", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                otherNightReminder = reader.GetString();
                continue;
            }
            if (string.Compare(property, "reminders", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reader.Read();
                List<string> tempList = [];
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    tempList.Add(reader.GetString());
                    reader.Read();
                }
                reminders = tempList.NullIfEmpty()?.ToArray();
                continue;
            }
            if (string.Compare(property, "remindersGlobal", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reader.Read();
                List<string> tempList = [];
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    tempList.Add(reader.GetString());
                    reader.Read();
                }
                remindersGlobal = tempList.NullIfEmpty()?.ToArray();
                continue;
            }
            if (string.Compare(property, "setup", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                setup = reader.GetBoolean();
                continue;
            }
            if (string.Compare(property, "special", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reader.Read();
                List<CharacterIntegration> tempList = [];
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    reader.Read();
                    string specialType = null;
                    string specialName = null;
                    object specialValue = null;
                    string specialTime = null;
                    string specialGlobal = null;
                    while (reader.TokenType != JsonTokenType.EndObject)
                    {
                        if (reader.TokenType != JsonTokenType.PropertyName)
                        {
                            reader.Read();
                            continue;
                        }
                        string specialProperty = reader.GetString();
                        if (string.Compare(specialProperty, "type", options.PropertyNameCaseInsensitive) == 0)
                        {
                            reader.Read();
                            specialType = reader.GetString();
                        }
                        else if (string.Compare(specialProperty, "name", options.PropertyNameCaseInsensitive) == 0)
                        {
                            reader.Read();
                            specialName = reader.GetString();
                        }
                        else if (string.Compare(specialProperty, "value", options.PropertyNameCaseInsensitive) == 0)
                        {
                            reader.Read();
                            if (reader.TokenType == JsonTokenType.Number)
                            {
                                specialValue = reader.GetInt32();
                            }
                            else
                            {
                                specialValue = reader.GetString();
                            }
                        }
                        else if (string.Compare(specialProperty, "time", options.PropertyNameCaseInsensitive) == 0)
                        {
                            reader.Read();
                            specialTime = reader.GetString();
                        }
                        else if (string.Compare(specialProperty, "global", options.PropertyNameCaseInsensitive) == 0)
                        {
                            reader.Read();
                            specialGlobal = reader.GetString();
                        }
                        reader.Read();
                    }
                    tempList.Add(new CharacterIntegration(specialName, specialType, specialValue, specialTime, specialGlobal));
                    reader.Read();
                }
                special = tempList.NullIfEmpty()?.ToArray();
                continue;
            }
        }
        return new Character(id, name, Enum.Parse<Team>(team, true), ability, edition, flavor, firstNight, firstNightReminder, otherNight, otherNightReminder, reminders, remindersGlobal, setup, special);
    }
    public override void Write(Utf8JsonWriter writer, Character value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (value == null || value.Empty)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            if (value.Id != null || !ignoreNull)
            {
                if (value.Id == null)
                {
                    writer.WriteNull("id");
                }
                else
                {
                    writer.WriteString("id", value.Id);
                }
            }
            if (value.Name != null || !ignoreNull)
            {
                if (value.Name == null)
                {
                    writer.WriteNull("name");
                }
                else
                {
                    writer.WriteString("name", value.Name);
                }
            }
            writer.WriteString("team", value.Team.ToString().ToLower());
            if (value.Ability != null || !ignoreNull)
            {
                if (value.Ability == null)
                {
                    writer.WriteNull("ability");
                }
                else
                {
                    writer.WriteString("ability", value.Ability);
                }
            }
            if (value.Edition != null || !ignoreNull)
            {
                if (value.Edition == null)
                {
                    writer.WriteNull("edition");
                }
                else
                {
                    writer.WriteString("edition", value.Edition);
                }
            }
            if (value.Images != null || !ignoreNull)
            {
                Uri[] images = value.Images;
                if (images == null || images.Length == 0)
                {
                    writer.WriteNull("image");
                }
                else if (images.Length == 1)
                {
                    writer.WriteString("image", images[0].AbsoluteUri);
                }
                else
                {
                    writer.WriteStartArray("image");
                    for (int i = 0; i < images.Length; i++)
                    {
                        Uri image = images[i];
                        if (image == null || image.AbsoluteUri == null)
                        {
                            if (ignoreNull)
                            {
                                continue;
                            }
                            writer.WriteNullValue();
                            continue;
                        }
                        writer.WriteStringValue(image.AbsoluteUri);
                    }
                    writer.WriteEndArray();
                }
            }
            if (value.Flavour != null || !ignoreNull)
            {
                if (value.Flavour == null)
                {
                    writer.WriteNull("flavor");
                }
                else
                {
                    writer.WriteString("flavor", value.Flavour);
                }
            }
            if (value.FirstNight >= 0 || !ignoreNull)
            {
                if (value.FirstNight < 0)
                {
                    writer.WriteNull("firstNight");
                }
                else
                {
                    writer.WriteNumber("firstNight", value.FirstNight);
                }
            }
            if (value.FirstNightReminder != null || !ignoreNull)
            {
                if (value.FirstNightReminder == null)
                {
                    writer.WriteNull("firstNightReminder");
                }
                else
                {
                    writer.WriteString("firstNightReminder", value.FirstNightReminder);
                }
            }
            if (value.OtherNight >= 0 || !ignoreNull)
            {
                if (value.OtherNight < 0)
                {
                    writer.WriteNull("otherNight");
                }
                else
                {
                    writer.WriteNumber("otherNight", value.OtherNight);
                }
            }
            if (value.OtherNightReminder != null || !ignoreNull)
            {
                if (value.OtherNightReminder == null)
                {
                    writer.WriteNull("otherNightReminder");
                }
                else
                {
                    writer.WriteString("otherNightReminder", value.OtherNightReminder);
                }
            }
            if (value.Reminders != null || !ignoreNull)
            {
                string[] reminders = value.Reminders;
                if (reminders == null || reminders.Length == 0)
                {
                    writer.WriteNull("reminders");
                }
                else
                {
                    writer.WriteStartArray("reminders");
                    for (int i = 0; i < reminders.Length; i++)
                    {
                        string reminder = reminders[i];
                        if (reminder == null)
                        {
                            if (ignoreNull)
                            {
                                continue;
                            }
                            writer.WriteNullValue();
                            continue;
                        }
                        writer.WriteStringValue(reminder);
                    }
                    writer.WriteEndArray();
                }
            }
            if (value.GlobalReminders != null || !ignoreNull)
            {
                string[] remindersGlobal = value.Reminders;
                if (remindersGlobal == null || remindersGlobal.Length == 0)
                {
                    writer.WriteNull("remindersGlobal");
                }
                else
                {
                    writer.WriteStartArray("remindersGlobal");
                    for (int i = 0; i < remindersGlobal.Length; i++)
                    {
                        string reminder = remindersGlobal[i];
                        if (reminder == null)
                        {
                            if (ignoreNull)
                            {
                                continue;
                            }
                            writer.WriteNullValue();
                            continue;
                        }
                        writer.WriteStringValue(reminder);
                    }
                    writer.WriteEndArray();
                }
            }
            writer.WriteBoolean("setup", value.Setup);
            if (value.Jinxes != null || !ignoreNull)
            {
                Jinx[] jinxes = value.Jinxes;
                if (jinxes == null || jinxes.Length == 0)
                {
                    writer.WriteNull("jinxes");
                }
                else
                {
                    writer.WriteStartArray("jinxes");
                    for (int i = 0; i < jinxes.Length; i++)
                    {
                        Jinx jinx = jinxes[i];
                        if (jinx.Empty)
                        {
                            if (ignoreNull)
                            {
                                continue;
                            }
                            writer.WriteNullValue();
                            continue;
                        }
                        JsonSerializer.Serialize(writer, jinx, options);
                    }
                    writer.WriteEndArray();
                }
            }
            if (value.Special != null || !ignoreNull)
            {
                CharacterIntegration[] special = value.Special;
                if (special == null || special.Length == 0)
                {
                    writer.WriteNull("special");
                }
                else
                {
                    writer.WriteStartArray("special");
                    for (int i = 0; i < special.Length; i++)
                    {
                        CharacterIntegration integration = special[i];
                        if (integration.Empty)
                        {
                            if (ignoreNull)
                            {
                                continue;
                            }
                            writer.WriteNullValue();
                            continue;
                        }
                        JsonSerializer.Serialize(writer, integration, options);
                    }
                    writer.WriteEndArray();
                }
            }
        }
        writer.WriteEndObject();
    }
}
public class JinxConverter : JsonConverter<Jinx>
{
    public override Jinx Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string id = null;
        string reason = null;
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }
            string property = reader.GetString();
            if (string.Compare(property, "id", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                id = reader.GetString();
                continue;
            }
            if (string.Compare(property, "reason", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                reason = reader.GetString();
                continue;
            }
        }
        return new Jinx(id, reason);
    }
    public override void Write(Utf8JsonWriter writer, Jinx value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (value.Empty)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            if (value.Id != null || !ignoreNull)
            {
                if (value.Id == null)
                {
                    writer.WriteNull("id");
                }
                else
                {
                    writer.WriteString("id", value.Id);
                }
            }
            if (value.Reason != null || !ignoreNull)
            {
                if (value.Reason == null)
                {
                    writer.WriteNull("reason");
                }
                else
                {
                    writer.WriteString("reason", value.Reason);
                }
            }
        }
        writer.WriteEndObject();
    }
}
public class CharacterIntegrationConverter : JsonConverter<CharacterIntegration>
{
    public override CharacterIntegration Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string type = null;
        string name = null;
        object value = null;
        string time = null;
        string global = null;
        int startDepth = reader.CurrentDepth;
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndObject || reader.CurrentDepth != startDepth))
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }
            string property = reader.GetString();
            if (string.Compare(property, "type", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                type = reader.GetString();
                continue;
            }
            if (string.Compare(property, "name", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                name = reader.GetString();
                continue;
            }
            if (string.Compare(property, "value", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                if (reader.TokenType == JsonTokenType.Number)
                {
                    value = reader.GetInt32();
                    continue;
                }
                value = reader.GetString();
                continue;
            }
            if (string.Compare(property, "time", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                time = reader.GetString();
                continue;
            }
            if (string.Compare(property, "global", options.PropertyNameCaseInsensitive) == 0)
            {
                reader.Read();
                global = reader.GetString();
                continue;
            }
        }
        return new CharacterIntegration(type, name, value, time, global);
    }
    public override void Write(Utf8JsonWriter writer, CharacterIntegration value, JsonSerializerOptions options)
    {
        bool ignoreNull = options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingNull || options.DefaultIgnoreCondition == JsonIgnoreCondition.WhenWritingDefault;
        if (value.Empty)
        {
            if (ignoreNull)
            {
                return;
            }
            writer.WriteNullValue();
            return;
        }
        writer.WriteStartObject();
        if (options.DefaultIgnoreCondition != JsonIgnoreCondition.Always)
        {
            writer.WriteString("type", value.Type.ToString().ToLower());
            StringBuilder nameBuilder = new(value.Name.ToString());
            for (int i = 1; i < nameBuilder.Length; i++)
            {
                char thisChar = nameBuilder[i];
                if (!char.IsUpper(thisChar))
                {
                    continue;
                }
                nameBuilder.Insert(i, '-');
                break;
            }
            writer.WriteString("name", nameBuilder.ToString().ToLower());
            if (value.Value != null || !ignoreNull)
            {
                if (value.Value == null)
                {
                    writer.WriteNull("value");
                }
                else if (value.Value is int valueInt || int.TryParse(value.Value.ToString(), out valueInt))
                {
                    writer.WriteNumber("value", valueInt);
                }
                else
                {
                    writer.WriteString("value", value.Value.ToString());
                }
            }
            if (value.Time != null || !ignoreNull)
            {
                if (value.Time == null)
                {
                    writer.WriteNull("time");
                }
                else
                {
                    StringBuilder timeBuilder = new(value.Time.Value.ToString());
                    timeBuilder[0] = char.ToLower(timeBuilder[0]);
                    writer.WriteString("time", timeBuilder.ToString());
                }
            }
            if (value.Global != null || !ignoreNull)
            {
                if (value.Global == null)
                {
                    writer.WriteNull("global");
                }
                else
                {
                    writer.WriteString("global", value.Global.Value.ToString().ToLower());
                }
            }
        }
        writer.WriteEndObject();
    }
}