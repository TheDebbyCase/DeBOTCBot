using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using DSharpPlus.Entities;
using System.Runtime.CompilerServices;
using System.Text.Json;
namespace DeBOTCBot
{
    public static class Extensions
    {
        public const string Vowels = "aeiouAEIOU";
        public static async Task<ulong> RespondRegistered(this CommandContext context, ServerInfo info, DiscordMessageBuilder builder)
        {
            return info.RegisterMessage(await context.EditResponseAsync(builder));
        }
        public static async Task<ulong> RespondRegistered(this CommandContext context, ServerInfo info, string content)
        {
            return await context.RespondRegistered(info, new DiscordMessageBuilder().WithContent(content));
        }
        public static async Task<ulong> FollowupRegistered(this SlashCommandContext context, ServerInfo info, DiscordFollowupMessageBuilder builder)
        {
            return info.RegisterMessage(await context.FollowupAsync(builder));
        }
        public static async Task<ulong> FollowupRegistered(this SlashCommandContext context, ServerInfo info, string content, bool ephemeral = false)
        {
            return await context.FollowupRegistered(info, new DiscordFollowupMessageBuilder().WithContent(content).AsEphemeral(ephemeral));
        }
        public static Dictionary<TKey, TValue> Merge<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, params Dictionary<TKey, TValue>[] toMerge)
        {
            dictionary ??= [];
            IEnumerable<KeyValuePair<TKey, TValue>> dictBuilder = dictionary;
            for (int i = 0; i < toMerge.Length; i++)
            {
                dictBuilder = dictBuilder.Concat(toMerge[i]);
            }
            return dictBuilder.ToDictionary();
        }
        public static bool VowelStart(this string toCheck)
        {
            return Vowels.Contains(toCheck.First());
        }
        public static bool VowelStart(this string toCheck, out string aOrAn, bool capsStart = false, bool allCaps = false)
        {
            bool result = VowelStart(toCheck);
            aOrAn = "a";
            if (capsStart)
            {
                aOrAn = aOrAn.ToUpper();
            }
            if (result)
            {
                aOrAn += "n";
            }
            if (allCaps)
            {
                aOrAn = aOrAn.ToUpper();
            }
            return result;
        }
        public static int Length(this ITuple tuple)
        {
            return tuple.Length;
        }
        public static T Value<T>(this ITuple tuple, int index)
        {
            if (index < 0 || index >= tuple.Length)
            {
                throw new IndexOutOfRangeException("Tuple index must be a value above or equal to zero and below the size of the tuple!");
            }
            if (tuple[index].GetType() != typeof(T))
            {
                throw new InvalidCastException($"Tuple value at index: \"{index}\" is not of the generic type!");
            }   
            return (T)tuple[index];
        }
        public static object Value(this ITuple tuple, int index)
        {
            if (index < 0 || index >= tuple.Length)
            {
                throw new IndexOutOfRangeException("Tuple index must be a value above or equal to zero and below the size of the tuple!");
            }
            return tuple[index];
        }
        public static Dictionary<T1, T2> TupleListToDict<T1, T2>(this List<(T1, T2)> tuples)
        {
            Dictionary<T1, T2> dict = [];
            for (int i = 0; i < tuples.Count; i++)
            {
                (T1, T2) tuple = tuples[i];
                dict.TryAdd(tuple.Item1, tuple.Item2);
            }
            return dict;
        }
        public static bool AreSimilar(this string[] strings)
        {
            for (int i = 0; i < strings.Length; i++)
            {
                string currentString = strings[i];
                currentString = currentString.Replace("'", "").Replace("&", "and").Replace(" ", "").ToLower();
                strings[i] = currentString;
            }
            return strings.Distinct().Count() == 1;
        }
        public static bool AreSimilar(this string first, string other)
        {
            return first.AreSimilar([other]);

        }
        public static bool AreSimilar(this string first, string[] others)
        {
            if (others == null)
            {
                return false;
            }
            int newArraySize = 1 + others.Length;
            string[] strings = new string[newArraySize];
            for (int i = 0; i < others.Length; i++)
            {
                strings[i] = others[i];
            }
            strings[^1] = first;
            return strings.AreSimilar();
        }
        public static string ValidFileName(this string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
            {
                name = name.Replace(invalid[i].ToString(), "");
            }
            return name;
        }
        public static T Random<T>(this List<T> list)
        {
            if (list == null || (list != null && list.Count == 0))
            {
                return default;
            }
            return list[System.Random.Shared.Next(0, list.Count)];
        }
        public static bool LengthWithin(this string value, int max, int min = 0)
        {
            return value.Length > min && value.Length <= max;
        }
        public static IEnumerable<T> NullIfEmpty<T>(this IEnumerable<T> array)
        {
            if (array is null || (array is not null && !array.Any()))
            {
                return null;
            }
            return array;
        }
        public static string Truncate(this string value, int max)
        {
            if (value == null)
            {
                return value;
            }
            return new string([..(value as IEnumerable<char>).Truncate(max)]);
        }
        public static IEnumerable<T> Trim<T>(this IEnumerable<T> array)
        {
            if (array == null)
            {
                return array;
            }
            return array.Where((x) => x != null).NullIfEmpty();
        }
        public static IEnumerable<T> Truncate<T>(this IEnumerable<T> array, int max)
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
        public static Nullable<JsonElement> GetPropertyOrNull(this JsonElement element, string id)
        {
            Nullable<JsonElement> result;
            try
            {
                result = element.GetProperty(id);
            }
            catch
            {
                result = null;
            }
            return result;
        }
        public static string GetPropertyString(this JsonElement element, string id)
        {
            Nullable<JsonElement> property = element.GetPropertyOrNull(id);
            if (property.HasValue)
            {
                return property.Value.GetString();
            }
            return null;
        }
        public static int GetPropertyInt(this JsonElement element, string id)
        {
            Nullable<JsonElement> property = element.GetPropertyOrNull(id);
            if (property.HasValue)
            {
                return property.Value.GetInt32();
            }
            return -1;
        }
        public static bool GetPropertyBool(this JsonElement element, string id)
        {
            Nullable<JsonElement> property = element.GetPropertyOrNull(id);
            if (property.HasValue)
            {
                return property.Value.GetBoolean();
            }
            return false;
        }
        public static string[] GetPropertyStringArray(this JsonElement element, string id)
        {
            Nullable<JsonElement> property = element.GetPropertyOrNull(id);
            string[] propertyArray = null;
            if (property.HasValue)
            {
                propertyArray = [..property.Value.EnumerateArray().Select((x) => x.GetString())];
            }
            return propertyArray;
        }
    }
}