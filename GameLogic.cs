using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using DeBOTCBot.Serialization;
using DeBOTCBot.Utilities;
using DSharpPlus.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Web;
namespace DeBOTCBot.Game;
public class ScriptFull(ScriptData script, List<string> vanillaCharacterArray, List<Character> customCharacterArray = null)
{
    internal ScriptFull(ScriptData script, IEnumerable<string> vanillaCharacters, IEnumerable<Character> customCharacters = null) : this(script, vanillaCharacters?.ToList(), customCharacters?.ToList()) { }
    internal List<Character> CustomCharacters { get; } = customCharacterArray?.Where(x => x != null && !x.Empty).ToList() ?? [];
    internal List<string> VanillaCharacters { get; } = vanillaCharacterArray?.Where(x => !string.IsNullOrEmpty(x)).ToList() ?? [];
    internal string[] AllIds
    {
        get
        {
            if (CustomCharacters == null)
            {
                return [..VanillaCharacters];
            }
            else if (VanillaCharacters == null)
            {
                return [..CustomCharacters.Select(x => x.Id)];
            }
            return [..VanillaCharacters, ..CustomCharacters.Select(x => x.Id)];
        }
    }
    internal bool IsValid => Script != null && !Script.Empty && AllIds.LengthWithin(200, 3) && !AllIds.Any(string.IsNullOrWhiteSpace);
    internal ScriptData Script { get; } = script;
    internal CustomScriptData CustomScript => Script.IsCustom ? (CustomScriptData)Script : null;
    internal bool UpdatedCharacters { get; set; } = true;
    private Dictionary<Team, List<Character>> AllCharacters { get; set; } = [];
    internal async Task<Dictionary<Team, List<Character>>> GetAllCharacters()
    {
        if (!UpdatedCharacters)
        {
            return AllCharacters;
        }
        AllCharacters.Clear();
        for (int i = 0; i < VanillaCharacters.Count; i++)
        {
            Character character = await DataStorage.GetCharacter(VanillaCharacters[i]);
            if (AllCharacters.TryGetValue(character.Team, out List<Character> teamList))
            {
                teamList.Add(character);
                continue;
            }
            AllCharacters.Add(character.Team, [character]);
        }
        for (int i = 0; i < CustomCharacters.Count; i++)
        {
            Character character = CustomCharacters[i];
            if (AllCharacters.TryGetValue(character.Team, out List<Character> teamList))
            {
                teamList.Add(character);
                continue;
            }
            AllCharacters.Add(character.Team, [character]);
        }
        for (Team i = 0; i <= Team.Loric; i++)
        {
            if (!AllCharacters.TryGetValue(i, out List<Character> teamList))
            {
                continue;
            }
            teamList.Sort(Character.ScriptComparison);
        }
        UpdatedCharacters = false;
        return AllCharacters;
    }
    internal bool IsValidNightOrderEntry(string entry, bool first)
    {
        return entry.IsValidNightOrderEntry(first, AllIds);
    }
    internal async Task<string[]> GetDefaultNightOrder(bool first)
    {
        List<string> orderItems = [];
        List<Character> allCharacters = [..(await GetAllCharacters()).SelectMany(x => x.Value)];
        int dawnIndex = await DataStorage.GetOrderOf(first, "dawn");
        int duskIndex = await DataStorage.GetOrderOf(first, "dusk");
        int minionIndex = -1;
        int demonIndex = -1;
        if (first)
        {
            allCharacters.Sort(Character.FirstNightComparison);
            minionIndex = await DataStorage.GetFirstOrderOf("minioninfo");
            demonIndex = await DataStorage.GetFirstOrderOf("demoninfo");
        }
        else
        {
            allCharacters.Sort(Character.OtherNightComparison);
        }
        bool preDawn = true;
        bool preMinion = !first;
        bool preDemon = !first;
        bool preDusk = true;
        for (int i = 0; i < allCharacters.Count; i++)
        {
            Character character = allCharacters[i];
            int index = character.GetNightOrder(first);
            if (index == -1)
            {
                continue;
            }
            if (preDusk && index > duskIndex)
            {
                preDusk = false;
                orderItems.Add("dusk");
            }
            if (preMinion && index > minionIndex)
            {
                preMinion = false;
                orderItems.Add("minioninfo");
            }
            if (preDemon && index > demonIndex)
            {
                preDemon = false;
                orderItems.Add("demoninfo");
            }
            if (preDawn && index > dawnIndex)
            {
                preDawn = false;
                orderItems.Add("dawn");
            }
            orderItems.Add(character.Id);
        }
        if (preDusk)
        {
            orderItems.Add("dusk");
        }
        if (first)
        {
            if (preMinion)
            {
                orderItems.Add("minioninfo");
            }
            if (preDemon)
            {
                orderItems.Add("demoninfo");
            }
        }
        if (preDawn)
        {
            orderItems.Add("dawn");
        }
        return [..orderItems];
    }
}
public class ScriptPart
{
    public ScriptPart(string id, string name)
    {
        Id = id;
        Name = name;
    }
    private string id;
    private string name;
    internal string Id
    {
        get
        {
            return id;
        }
        set
        {
            id = value.NullIfEmpty()?.Trim().Truncate(30);
        }
    }
    internal string Name
    {
        get
        {
            return name;
        }
        set
        {
            name = value.NullIfEmpty()?.Trim().Truncate(50);
        }
    }
    internal virtual bool Empty => string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Name);
    internal virtual bool IsCustom => false;
}
public class ScriptData : ScriptPart
{
    public ScriptData(string id, string name, string logo, string almanac) : this(id, name, DeBUtils.UriCreate(logo), DeBUtils.UriCreate(almanac)) { }
    internal ScriptData(string id, string name, Uri logo, Uri almanac) : base(id, name)
    {
        Logo = logo;
        Almanac = almanac;
    }
    private string logo;
    private string almanac;
    internal Uri Logo
    {
        get
        {
            if (!Uri.TryCreate(logo, UriKind.Absolute, out Uri uri))
            {
                return null;
            }
            return uri;
        }
        set
        {
            logo = value?.AbsoluteUri.Truncate(250);
        }
    }
    internal Uri Almanac
    {
        get
        {
            if (!Uri.TryCreate(almanac, UriKind.Absolute, out Uri uri))
            {
                return null;
            }
            return uri;
        }
        set
        {
            almanac = value?.AbsoluteUri.Truncate(250);
        }
    }
}
public class CustomScriptData : ScriptData
{
    public CustomScriptData(string name, string author, string logo, bool hideTitle, string background, string almanac, string[] bootlegger, string[] firstNight, string[] otherNight) : this(name, author, DeBUtils.UriCreate(logo), hideTitle, DeBUtils.UriCreate(background), DeBUtils.UriCreate(almanac), bootlegger, firstNight, otherNight) { }
    internal CustomScriptData(string name, string author = null, Uri logo = null, bool hideTitle = false, Uri background = null, Uri almanac = null, IEnumerable<string> bootlegger = null, IEnumerable<string> firstNight = null, IEnumerable<string> otherNight = null) : base("_meta", name, logo, almanac)
    {
        Author = author;
        HideTitle = hideTitle;
        Background = background;
        Bootlegger = bootlegger.NullIfEmpty()?.ToArray();
        FirstNight = firstNight.NullIfEmpty()?.ToArray();
        OtherNight = otherNight.NullIfEmpty()?.ToArray();
    }
    private string author;
    private bool hideTitle;
    private string background;
    private string[] bootlegger;
    private string[] firstNight;
    private string[] otherNight;
    internal string Author
    {
        get
        {
            return author;
        }
        set
        {
            author = value.NullIfEmpty().Truncate(50);
        }
    }
    internal bool HideTitle
    {
        get
        {
            return hideTitle;
        }
        set
        {
            hideTitle = value;
        }
    }
    internal Uri Background
    {
        get
        {
            if (!Uri.TryCreate(background, UriKind.Absolute, out Uri uri))
            {
                return null;
            }
            return uri;
        }
        set
        {
            background = value?.AbsoluteUri.Truncate(250);
        }
    }
    internal string[] Bootlegger
    {
        get
        {
            if (bootlegger == null || bootlegger.Length == 0)
            {
                return null;
            }
            return bootlegger;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                bootlegger = null;
                return;
            }
            List<string> newBootleggers = [];
            for (int i = 0; newBootleggers.Count < 10 && i < value.Length; i++)
            {
                string newBootlegger = value[i];
                if (string.IsNullOrWhiteSpace(newBootlegger))
                {
                    continue;
                }
                newBootleggers.Add(newBootlegger.Replace('\n', ' '));
            }
            bootlegger = newBootleggers.NullIfEmpty()?.ToArray();
        }
    }
    internal string[] FirstNight
    {
        get
        {
            if (firstNight == null || firstNight.Length == 0)
            {
                return null;
            }
            return firstNight;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                firstNight = null;
                return;
            }
            List<string> newFirsts = [];
            for (int i = 0; i < 200 && i < value.Length; i++)
            {
                string newFirst = value[i];
                if (string.IsNullOrWhiteSpace(newFirst))
                {
                    continue;
                }
                newFirsts.Add(newFirst);
            }
            firstNight = newFirsts.NullIfEmpty()?.ToArray();
        }
    }
    internal string[] OtherNight
    {
        get
        {
            if (otherNight == null || otherNight.Length == 0)
            {
                return null;
            }
            return otherNight;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                otherNight = null;
                return;
            }
            List<string> newOthers = [];
            for (int i = 0; i < 200 && i < value.Length; i++)
            {
                string newOther = value[i];
                if (string.IsNullOrWhiteSpace(newOther))
                {
                    continue;
                }
                newOthers.Add(newOther);
            }
            firstNight = newOthers.NullIfEmpty()?.ToArray();
        }
    }
    internal override bool Empty => Id != "_meta" || base.Empty;
    internal override bool IsCustom => true;
    internal bool SetBootleggerRule(int index, string newRule, bool shift = false)
    {
        if (index < 0 || bootlegger == null)
        {
            return false;
        }
        if (index >= bootlegger.Length)
        {
            return AddBootleggerRule(newRule);
        }
        if (string.IsNullOrWhiteSpace(newRule))
        {
            return RemoveBootleggerRule(index);
        }
        if (shift)
        {
            string[] newBootlegger = new string[bootlegger.Length + 1];
            for (int i = 0; i < bootlegger.Length; i++)
            {
                if (i < index)
                {
                    newBootlegger[i] = bootlegger[i];
                    continue;
                }
                newBootlegger[i + 1] = bootlegger[i];
            }
            newBootlegger[index] = newRule.Replace('\n', ' ');
            bootlegger = newBootlegger;
            return true;
        }
        bootlegger[index] = newRule.Replace('\n', ' ');
        return true;
    }
    internal bool AddBootleggerRule(string newRule)
    {
        if (bootlegger?.Length == 10 || string.IsNullOrWhiteSpace(newRule))
        {
            return false;
        }
        int originalLength = bootlegger?.Length ?? 0;
        string[] newBootlegger = new string[originalLength + 1];
        for (int i = 0; i < originalLength; i++)
        {
            newBootlegger[i] = bootlegger[i];
        }
        newBootlegger[originalLength] = newRule.Replace('\n', ' ');
        bootlegger = newBootlegger;
        return true;
    }
    internal bool RemoveBootleggerRule(int index)
    {
        if (index < 0 || bootlegger == null || index >= bootlegger.Length)
        {
            return false;
        }
        string[] newBootlegger = new string[bootlegger.Length - 1];
        for (int i = 0; i < bootlegger.Length; i++)
        {
            if (i == index)
            {
                continue;
            }
            if (i < index)
            {
                newBootlegger[i] = bootlegger[i];
                continue;
            }
            newBootlegger[i - 1] = bootlegger[i];
        }
        bootlegger = newBootlegger;
        return true;
    }
    internal bool MoveBootleggerRule(int startIndex, int endIndex)
    {
        if (startIndex < 0 || endIndex < 0 || startIndex == endIndex || bootlegger == null || startIndex >= bootlegger.Length)
        {
            return false;
        }
        string targetRule = bootlegger[startIndex];
        RemoveBootleggerRule(startIndex);
        if (endIndex >= bootlegger.Length)
        {
            return AddBootleggerRule(targetRule);
        }
        if (endIndex > startIndex)
        {
            endIndex--;
        }
        return SetBootleggerRule(endIndex, targetRule, true);
    }
    internal bool SetNightEntry(bool first, int index, string newEntry, bool shift = false)
    {
        if (first)
        {
            return SetFirstNightEntry(index, newEntry, shift);
        }
        return SetOtherNightEntry(index, newEntry, shift);
    }
    internal bool AddNightEntry(bool first, string newEntry)
    {
        if (first)
        {
            return AddFirstNightEntry(newEntry);
        }
        return AddOtherNightEntry(newEntry);
    }
    internal bool RemoveNightEntry(bool first, int index)
    {
        if (first)
        {
            return RemoveFirstNightEntry(index);
        }
        return RemoveOtherNightEntry(index);
    }
    internal bool MoveNightEntry(bool first, int startIndex, int endIndex)
    {
        if (first)
        {
            return MoveFirstNightEntry(startIndex, endIndex);
        }
        return MoveOtherNightEntry(startIndex, endIndex);
    }
    internal bool SetFirstNightEntry(int index, string newEntry, bool shift = false)
    {
        if (index < 0)
        {
            return false;
        }
        if (index >= firstNight.Length)
        {
            return AddFirstNightEntry(newEntry);
        }
        if (string.IsNullOrWhiteSpace(newEntry))
        {
            return RemoveFirstNightEntry(index);
        }
        if (shift)
        {
            string[] newFirstNight = new string[firstNight.Length + 1];
            for (int i = 0; i < firstNight.Length; i++)
            {
                if (i < index)
                {
                    newFirstNight[i] = firstNight[i];
                    continue;
                }
                newFirstNight[i + 1] = firstNight[i];
            }
            newFirstNight[index] = newEntry;
            firstNight = newFirstNight;
            return true;
        }
        firstNight[index] = newEntry;
        return true;
    }
    internal bool AddFirstNightEntry(string newEntry)
    {
        if (firstNight?.Length == 200 || string.IsNullOrWhiteSpace(newEntry))
        {
            return false;
        }
        int originalLength = firstNight?.Length ?? 0;
        string[] newFirstNight = new string[originalLength + 1];
        for (int i = 0; i < originalLength; i++)
        {
            newFirstNight[i] = firstNight[i];
        }
        newFirstNight[originalLength] = newEntry;
        firstNight = newFirstNight;
        return true;
    }
    internal bool RemoveFirstNightEntry(int index)
    {
        if (index < 0 || index >= firstNight.Length)
        {
            return false;
        }
        string[] newFirstNight = new string[firstNight.Length - 1];
        for (int i = 0; i < firstNight.Length; i++)
        {
            if (i == index)
            {
                continue;
            }
            if (i < index)
            {
                newFirstNight[i] = firstNight[i];
                continue;
            }
            newFirstNight[i - 1] = firstNight[i];
        }
        firstNight = newFirstNight;
        return true;
    }
    internal bool MoveFirstNightEntry(int startIndex, int endIndex)
    {
        if (startIndex < 0 || endIndex < 0 || startIndex == endIndex || firstNight == null || startIndex >= firstNight.Length)
        {
            return false;
        }
        string targetEntry = firstNight[startIndex];
        RemoveFirstNightEntry(startIndex);
        if (endIndex >= firstNight.Length)
        {
            return AddFirstNightEntry(targetEntry);
        }
        if (endIndex > startIndex)
        {
            endIndex--;
        }
        return SetFirstNightEntry(endIndex, targetEntry, true);
    }
    internal bool SetOtherNightEntry(int index, string newEntry, bool shift = false)
    {
        if (index < 0)
        {
            return false;
        }
        if (index >= otherNight.Length)
        {
            return AddOtherNightEntry(newEntry);
        }
        if (string.IsNullOrWhiteSpace(newEntry))
        {
            return RemoveOtherNightEntry(index);
        }
        if (shift)
        {
            string[] newOtherNight = new string[otherNight.Length + 1];
            for (int i = 0; i < otherNight.Length; i++)
            {
                if (i < index)
                {
                    newOtherNight[i] = otherNight[i];
                    continue;
                }
                newOtherNight[i + 1] = otherNight[i];
            }
            newOtherNight[index] = newEntry;
            otherNight = newOtherNight;
            return true;
        }
        otherNight[index] = newEntry;
        return true;
    }
    internal bool AddOtherNightEntry(string newEntry)
    {
        if (otherNight?.Length == 200 || string.IsNullOrWhiteSpace(newEntry))
        {
            return false;
        }
        int originalLength = otherNight?.Length ?? 0;
        string[] newOtherNight = new string[originalLength + 1];
        for (int i = 0; i < originalLength; i++)
        {
            newOtherNight[i] = otherNight[i];
        }
        newOtherNight[originalLength] = newEntry;
        otherNight = newOtherNight;
        return true;
    }
    internal bool RemoveOtherNightEntry(int index)
    {
        if (index < 0 || index >= otherNight.Length)
        {
            return false;
        }
        string[] newOtherNight = new string[otherNight.Length - 1];
        for (int i = 0; i < otherNight.Length; i++)
        {
            if (i == index)
            {
                continue;
            }
            if (i < index)
            {
                newOtherNight[i] = otherNight[i];
                continue;
            }
            newOtherNight[i - 1] = otherNight[i];
        }
        otherNight = newOtherNight;
        return true;
    }
    internal bool MoveOtherNightEntry(int startIndex, int endIndex)
    {
        if (startIndex < 0 || endIndex < 0 || startIndex == endIndex || otherNight == null || startIndex >= otherNight.Length)
        {
            return false;
        }
        string targetEntry = otherNight[startIndex];
        RemoveOtherNightEntry(startIndex);
        if (endIndex >= otherNight.Length)
        {
            return AddOtherNightEntry(targetEntry);
        }
        if (endIndex > startIndex)
        {
            endIndex--;
        }
        return SetOtherNightEntry(endIndex, targetEntry, true);
    }
}
public class Character : ScriptPart
{
    public Character(string id, string name, string team, string ability, string edition, string[] image, string flavor, int firstNight, string firstNightReminder, int otherNight, string otherNightReminder, string[] reminders, string[] remindersGlobal, bool setup, string[] jinxes, string[] special) : this(id, name, Enum.Parse<Team>(team, true), ability, edition, image.NullIfEmpty()?.Select(x => DeBUtils.UriCreate(x)), flavor, firstNight, firstNightReminder, otherNight, otherNightReminder, reminders.NullIfEmpty(), remindersGlobal.NullIfEmpty(), setup, jinxes.NullIfEmpty()?.Select(Jinx.Parse), special.NullIfEmpty()?.Select(CharacterIntegration.Parse)) { }
    internal Character(string preId, string preName, Team preTeam, string preAbility, string preEdition = null, string preFlavour = null, int preFirstNight = -1, string preFirstNightRemind = null, int preOtherNight = -1, string preOtherNightRemind = null, IEnumerable<string> preRemindersLocal = null, IEnumerable<string> preRemindersGlobal = null, bool preSetup = false, IEnumerable<CharacterIntegration> preIntegrations = null) : base(preId, preName)
    {
        Team = preTeam;
        Ability = preAbility;
        Edition = preEdition;
        Flavour = preFlavour;
        FirstNight = preFirstNight;
        FirstNightReminder = preFirstNightRemind;
        OtherNight = preOtherNight;
        OtherNightReminder = preOtherNightRemind;
        Reminders = preRemindersLocal?.ToArray();
        GlobalReminders = preRemindersGlobal?.ToArray();
        Setup = preSetup;
        Special = preIntegrations?.ToArray();
    }
    internal Character(string id, string name, Team team, string ability, string edition = null, IEnumerable<Uri> images = null, string flavour = null, int firstNight = -1, string firstNightRemind = null, int otherNight = -1, string otherNightRemind = null, IEnumerable<string> remindersLocal = null, IEnumerable<string> remindersGlobal = null, bool setup = false, IEnumerable<Jinx> jinxes = null, IEnumerable<CharacterIntegration> integrations = null) : base(id, name)
    {
        Team = team;
        Ability = ability;
        Edition = edition;
        Images = images?.ToArray();
        Flavour = flavour;
        FirstNight = firstNight;
        FirstNightReminder = firstNightRemind;
        OtherNight = otherNight;
        OtherNightReminder = otherNightRemind;
        Reminders = remindersLocal?.ToArray();
        GlobalReminders = remindersGlobal?.ToArray();
        Setup = setup;
        Jinxes = jinxes?.ToArray();
        Special = integrations?.ToArray();
    }
    private string team;
    private string ability;
    private string edition;
    private string[] image;
    private string flavor;
    private int firstNight;
    private string firstNightReminder;
    private int otherNight;
    private string otherNightReminder;
    private string[] reminders;
    private string[] remindersGlobal;
    private bool setup;
    private Jinx[] jinxes;
    private CharacterIntegration[] special;
    internal Team Team
    {
        get
        {
            return Enum.Parse<Team>(team, true);
        }
        set
        {
            team = value.ToString().ToLower();
        }
    }
    internal string Ability
    {
        get
        {
            return ability;
        }
        set
        {
            ability = value.NullIfEmpty()?.Trim().Truncate(250);
        }
    }
    internal string Edition
    {
        get
        {
            return edition;
        }
        set
        {
            edition = value.NullIfEmpty()?.Trim().Truncate(50);
        }
    }
    internal Uri[] Images
    {
        get
        {
            if (image == null || image.Length == 0)
            {
                return null;
            }
            int size = 3;
            if (Team < Team.Traveller)
            {
                size = 2;
            }
            else if (Team > Team.Traveller)
            {
                size = 1;
            }
            List<Uri> uris = [];
            for (int i = 0; i < size; i++)
            {
                if (image.Length <= i)
                {
                    break;
                }
                if (!Uri.TryCreate(image[i], UriKind.Absolute, out Uri newUri))
                {
                    continue;
                }
                uris.Add(newUri);
            }
            return uris.NullIfEmpty()?.ToArray();
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                image = null;
                return;
            }
            List<string> newImages = [];
            for (int i = 0; i < value.Length; i++)
            {
                Uri uri = value[i];
                if (uri == null || !uri.IsAbsoluteUri)
                {
                    continue;
                }
                newImages.Add(uri.AbsoluteUri);
            }
            image = newImages.NullIfEmpty()?.ToArray();
        }
    }
    internal string Flavour
    {
        get
        {
            return flavor;
        }
        set
        {
            flavor = value.NullIfEmpty()?.Trim().Truncate(500);
        }
    }
    internal int FirstNight
    {
        get
        {
            return firstNight;
        }
        set
        {
            firstNight = Math.Max(-1, value);
        }
    }
    internal string FirstNightReminder
    {
        get
        {
            return firstNightReminder;
        }
        set
        {
            firstNightReminder = value.NullIfEmpty()?.Replace("*", "**").Replace(" :reminder:", string.Empty).Replace(":reminder: ", string.Empty).Trim().Truncate(500);
        }
    }
    internal int OtherNight
    {
        get
        {
            return otherNight;
        }
        set
        {
            otherNight = Math.Max(-1, value);
        }
    }
    internal string OtherNightReminder
    {
        get
        {
            return otherNightReminder;
        }
        set
        {
            otherNightReminder = value.NullIfEmpty()?.Replace("*", "**").Replace(" :reminder:", string.Empty).Replace(":reminder: ", string.Empty).Trim().Truncate(500);
        }
    }
    internal string[] Reminders
    {
        get
        {
            if (reminders == null || reminders.Length == 0)
            {
                return null;
            }
            return reminders;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                reminders = null;
                return;
            }
            List<string> newReminders = [];
            for (int i = 0; i < 20 && i < value.Length; i++)
            {
                string newReminder = value[i];
                if (string.IsNullOrEmpty(newReminder))
                {
                    continue;
                }
                newReminders.Add(newReminder.Trim().Truncate(30));
            }
            reminders = newReminders.NullIfEmpty()?.ToArray();
        }
    }
    internal string[] GlobalReminders
    {
        get
        {
            if (remindersGlobal == null || remindersGlobal.Length == 0)
            {
                return null;
            }
            return remindersGlobal;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                remindersGlobal = null;
                return;
            }
            List<string> newReminders = [];
            for (int i = 0; i < 20 && i < value.Length; i++)
            {
                string newReminder = value[i];
                if (string.IsNullOrEmpty(newReminder))
                {
                    continue;
                }
                newReminders.Add(newReminder.Trim().Truncate(25));
            }
            remindersGlobal = newReminders.NullIfEmpty()?.ToArray();
        }
    }
    internal bool Setup
    {
        get
        {
            return setup;
        }
        set
        {
            setup = value;
        }
    }
    internal Jinx[] Jinxes
    {
        get
        {
            if (jinxes == null || jinxes.Length == 0)
            {
                return null;
            }
            return jinxes;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                jinxes = null;
                return;
            }
            List<Jinx> newJinxes = [];
            for (int i = 0; i < value.Length; i++)
            {
                Jinx jinx = value[i];
                if (jinx.Empty)
                {
                    continue;
                }
                newJinxes.Add(jinx);
            }
            jinxes = newJinxes.NullIfEmpty()?.ToArray();
        }
    }
    internal CharacterIntegration[] Special
    {
        get
        {
            if (special == null || special.Length == 0)
            {
                return null;
            }
            return special;
        }
        set
        {
            if (value == null || value.Length == 0)
            {
                special = null;
                return;
            }
            List<CharacterIntegration> newSpecials = [];
            for (int i = 0; i < value.Length; i++)
            {
                CharacterIntegration integration = value[i];
                if (integration.Empty)
                {
                    continue;
                }
                newSpecials.Add(integration);
            }
            special = newSpecials.NullIfEmpty()?.ToArray();
        }
    }
    internal DiscordColor Colour => Team.GetTeamColour();
    internal override bool IsCustom => Edition == "custom";
    internal Uri GetIconUrl(Alignment alignment = Alignment.None)
    {
        int imageIndex = Team.GetImageIndex(alignment);
        if (Images == null || Images.Length <= imageIndex)
        {
            return Team.GetGenericIconUrl(alignment, false);
        }
        return Images[imageIndex];
    }
    internal int GetNightOrder(bool first)
    {
        return first ? firstNight : otherNight;
    }
    internal string GetNightOrderReminder(bool first)
    {
        return first ? firstNightReminder : otherNightReminder;
    }
    private static readonly string[][] scriptCompareGroups = [["You start knowing", "At night", "Each dusk\\*", "Each night", "Each night\\*", "Each day", "Once per game, at night", "Once per game, at night\\*", "Once per game, during the day", "Once per game", "On your 1st night", "On your 1st day"], ["You think", "You are", "You have", "You do not know", "You might", "You"], ["When you die", "When you learn that you died", "When"], ["If you die", "If you died", "If you are ”mad”", "If you", "If the Demon dies", "If the Demon kills", "If the Demon", "If both", "If there are 5 or more players alive", "If"], ["All players", "All"], ["The 1st time", "The"], ["Good", "Evil", "Players", "Minions"]];
    internal static int ScriptComparison(Character char1, Character char2)
    {
        int? baseComparison = BaseComparison(char1, char2);
        if (baseComparison.HasValue)
        {
            return baseComparison.Value;
        }
        int char1LowestGroup = scriptCompareGroups.Length;
        int char2LowestGroup = scriptCompareGroups.Length;
        int char1Lowest = 12;
        int char2Lowest = 12;
        for (int i = scriptCompareGroups.Length - 1; i >= 0; i--)
        {
            string[] group = scriptCompareGroups[i];
            for (int j = group.Length - 1; j >= 0; j--)
            {
                string compareString = group[j];
                if (char1.Ability.Contains(compareString))
                {
                    char1LowestGroup = i;
                    char1Lowest = j;
                }
                if (char2.Ability.Contains(compareString))
                {
                    char2LowestGroup = i;
                    char2Lowest = j;
                }
            }
        }
        return char1LowestGroup == char2LowestGroup ? (char1Lowest == char2Lowest ? (char1.Ability.Length == char2.Ability.Length ? (char1.Name.Length == char2.Name.Length ? string.Compare(char1.Name, char2.Name) : (char1.Name.Length < char2.Name.Length ? -1 : 1)) : (char1.Ability.Length < char2.Ability.Length ? -1 : 1)) : (char1Lowest < char2Lowest ? -1 : 1)) : (char1LowestGroup < char2LowestGroup ? -1 : 1);
    }
    internal static int FirstNightComparison(Character char1, Character char2)
    {
        int? baseComparison = BaseComparison(char1, char2);
        if (baseComparison.HasValue)
        {
            return baseComparison.Value;
        }
        return NightComparison(char1.GetNightOrder(true), char1.IsCustom, char2.GetNightOrder(true), char2.IsCustom);
    }
    internal static int OtherNightComparison(Character char1, Character char2)
    {
        int? baseComparison = BaseComparison(char1, char2);
        if (baseComparison.HasValue)
        {
            return baseComparison.Value;
        }
        return NightComparison(char1.GetNightOrder(false), char1.IsCustom, char2.GetNightOrder(false), char2.IsCustom);
    }
    private static int NightComparison(int char1Order, bool char1Custom, int char2Order, bool char2Custom)
    {
        return char1Order == char2Order ? (char1Custom ? (char2Custom ? 0 : -1) : (char2Custom ? 1 : 0)) : (char1Order > char2Order ? 1 : -1);
    }
    private static int? BaseComparison(Character char1, Character char2)
    {
        if (char1 == null || char1.Empty)
        {
            if (char2 == null || char2.Empty)
            {
                return 0;
            }
            return -1;
        }
        if (char2 == null || char2.Empty)
        {
            return 1;
        }
        return null;
    }
}
public struct Jinx
{
    public Jinx(string id, string reason)
    {
        Id = id;
        Reason = reason;
    }
    private string id;
    private string reason;
    internal string Id
    {
        readonly get
        {
            return id;
        }
        set
        {
            id = value.NullIfEmpty().Truncate(50);
        }
    }
    internal string Reason
    {
        readonly get
        {
            return reason;
        }
        set
        {
            reason = value.NullIfEmpty().Truncate(500);
        }
    }
    internal readonly bool Empty
    {
        get
        {
            return string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Reason);
        }
    }
    public readonly override string ToString()
    {
        return string.Join('\\', id, reason);
    }
    public override readonly bool Equals(object obj)
    {
        return obj is Jinx jinx && Id == jinx.Id;
    }
    internal static bool TryParse<T>(T toParse, out Jinx jinx)
    {
        jinx = Parse(toParse);
        return !jinx.Empty;
    }
    internal static Jinx Parse<T>(T toParse)
    {
        if (toParse == null)
        {
            return default;
        }
        string[] values = toParse.ToString().Split('\\');
        if (values.Length != 2)
        {
            return default;
        }
        return new(values[0], values[1]);
    }
    public static bool operator == (Jinx left, Jinx right)
    {
        return left.Equals(right);
    }
    public static bool operator != (Jinx left, Jinx right)
    {
        return !left.Equals(right);
    }
    public override readonly int GetHashCode()
    {
        return Id.GetHashCode() + Reason.GetHashCode();
    }
}
public struct CharacterIntegration
{
    public CharacterIntegration(string name, string type, object value, string time, string global) : this(Enum.Parse<SpecialAbilityName>(name.Replace("-", string.Empty), true), Enum.Parse<SpecialAbilityType>(type, true), value is int valueInt || int.TryParse(value?.ToString(), out valueInt) ? valueInt : value, DeBUtils.EnumParseNullable<GameTime>(time, true), DeBUtils.EnumParseNullable<GlobalAbility>(global, true)) { }
    internal CharacterIntegration(SpecialAbilityName name, SpecialAbilityType type, object value = null, GameTime? time = null, GlobalAbility? global = null)
    {
        Name = name;
        Type = type;
        Value = value;
        Time = time;
        Global = global;
    }
    private string name;
    private string type;
    private object value;
    private string time;
    private string global;
    internal SpecialAbilityName Name
    {
        readonly get
        {
            return Enum.Parse<SpecialAbilityName>(name.Replace("-", string.Empty), true);
        }
        set
        {
            StringBuilder builder = new(value.ToString());
            for (int i = 1; i < builder.Length; i++)
            {
                char thisChar = builder[i];
                if (!char.IsUpper(thisChar))
                {
                    continue;
                }
                builder.Insert(i, '-');
                break;
            }
            name = builder.ToString().ToLower();
        }
    }
    internal SpecialAbilityType Type
    {
        readonly get
        {
            return Enum.Parse<SpecialAbilityType>(type, true);
        }
        set
        {
            type = value.ToString().ToLower();
        }
    }
    internal object Value
    {
        readonly get
        {
            return value is int valueInt || int.TryParse(value?.ToString(), out valueInt) ? valueInt : value;
        }
        set
        {
            if (value is string valueString)
            {
                this.value = valueString.NullIfEmpty().Truncate(50);
                return;
            }
            if (value is int valueInt)
            {
                this.value = valueInt.ToString();
                return;
            }
            this.value = null;
        }
    }
    internal GameTime? Time
    {
        readonly get
        {
            return DeBUtils.EnumParseNullable<GameTime>(time, true);
        }
        set
        {
            if (!value.HasValue)
            {
                time = null;
                return;
            }
            StringBuilder builder = new(value.Value.ToString());
            builder[0] = char.ToLower(builder[0]);
            time = builder.ToString();
        }
    }
    internal GlobalAbility? Global
    {
        readonly get
        {
            return DeBUtils.EnumParseNullable<GlobalAbility>(global, true);
        }
        set
        {
            if (!value.HasValue)
            {
                global = null;
                return;
            }
            global = value.Value.ToString().ToLower();
        }
    }
    internal readonly bool Empty => string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(type);
    public readonly override string ToString()
    {
        return string.Join('\\', name, type, value, time, global);
    }
    internal static bool TryParse<T>(T toParse, out CharacterIntegration integration)
    {
        integration = Parse(toParse);
        return !integration.Empty;
    }
    internal static CharacterIntegration Parse<T>(T toParse)
    {
        if (toParse == null)
        {
            return default;
        }
        string[] values = toParse.ToString().Split('\\');
        if (values.Length != 5)
        {
            return default;
        }
        string name = values[0].Replace("-", string.Empty);
        string type = values[1];
        string time = values[3];
        string global = values[4];
        if (!Enum.TryParse<SpecialAbilityName>(name, true, out _) || !Enum.TryParse<SpecialAbilityType>(type, true, out _))
        {
            return default;
        }
        string value = values[2];
        if (int.TryParse(values[2], out int valueInt))
        {
            if (value != valueInt.ToString())
            {
                return default;
            }
            return new(name, type, valueInt, time, global);
        }
        return new(name, type, value, time, global);
    }
}
public enum SpecialAbilityName
{
    Grimoire,
    Pointing,
    GhostVotes,
    DistributeRoles,
    BagDisabled,
    BagDuplicate,
    EvilDuplicate,
    GoodDuplicate,
    Multiplier,
    Hidden,
    ReplaceCharacter,
    Player,
    Card,
    OpenEyes,
    Public
}
public enum GameTime
{
    Pregame,
    Day,
    Night,
    FirstNight,
    FirstDay,
    OtherNight,
    OtherDay
}
public enum SpecialAbilityType
{
    Selection,
    Ability,
    Signal,
    Vote,
    Reveal,
    Player,
    Reminder
}
public enum GlobalAbility
{
    Townsfolk,
    Outsider,
    Minion,
    Demon,
    Traveller,
    Dead
}
public enum DeathState
{
    Alive,
    Dead,
    NoVote
}
public enum Team
{
    Townsfolk,
    Outsider,
    Minion,
    Demon,
    Traveller,
    Fabled,
    Loric
}
public enum Alignment
{
    None,
    Good,
    Evil,
    Either
}
internal readonly struct GameInfo(string sessionId, string language, string edition, string phase, IEnumerable<string> storytellers, IEnumerable<PlayerInfo> players, IEnumerable<string> spectators)
{
    public GameInfo(string sessionId) : this(sessionId, string.Empty, string.Empty, string.Empty, [], [], []) { }
    public GameInfo() : this(string.Empty) { }
    internal readonly string sessionId = sessionId;
    internal readonly string language = language;
    internal readonly string edition = edition;
    internal readonly string phase = phase;
    internal readonly string[] storytellers = [.. storytellers];
    internal readonly PlayerInfo[] players = [.. players];
    internal readonly string[] spectators = [.. spectators];
    internal readonly bool Empty => string.IsNullOrWhiteSpace(sessionId) || (storytellers.Length == 0 && players.Length == 0 && spectators.Length == 0);
    internal static async Task<GameInfo> GetGameInfo(string sessionName)
    {
        using HttpRequestMessage request = DeBUtils.DefaultRequest(HtmlEncoder.Default.Encode(sessionName));
        using HttpResponseMessage httpResponse = await DeBOTCBot.AppHTTP.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if (!httpResponse.IsSuccessStatusCode)
        {
            DeBOTCBot.Logger.LogError("Failed to get {arg0} game data! HTTP Response: {arg1}", sessionName, httpResponse.StatusCode);
            return new(sessionName);
        }
        using Stream stream = await httpResponse.Content.ReadAsStreamAsync();
        IHtmlDocument doc = await DeBUtils.DefaultParser.ParseDocumentAsync(stream);
        string desc = doc.GetElementsByTagName("meta").SingleOrDefault((x) => x.GetAttribute("property") == "og:description")?.GetAttribute("content");
        if (string.IsNullOrEmpty(desc) || desc.StartsWith('T'))
        {
            return new(sessionName);
        }
        try
        {
            if (!int.TryParse(doc.Title.Split('(').LastOrDefault()?.Split(' ').FirstOrDefault(), out int seatsOpen))
            {
                seatsOpen = 0;
            }
            int storytellerCount = 0;
            string[] storytellers = null;
            int playerCount = 0;
            PlayerInfo[] players = null;
            IElement[] ulElements = [.. doc.GetElementsByTagName("ul")];
            if (ulElements != null && ulElements.Length >= 2)
            {
                IElement storytellersElement = ulElements[0];
                if (storytellersElement.ClassName == "storytellers")
                {
                    storytellerCount = storytellersElement.ChildElementCount;
                    storytellers = new string[storytellerCount];
                    int skipped = 0;
                    for (int i = 0; i < storytellerCount; i++)
                    {
                        IElement element = storytellersElement.Children[i];
                        if (!ulong.TryParse(element.Id, out ulong id))
                        {
                            skipped++;
                            continue;
                        }
                        storytellers[i - skipped] = string.Join(' ', element.TextContent).Replace("&amp;", "&");
                    }
                }
                IElement playersElement = ulElements[1];
                if (playersElement.ClassName == "players")
                {
                    playerCount = playersElement.ChildElementCount - seatsOpen;
                    players = new PlayerInfo[playerCount];
                    int skipped = 0;
                    for (int i = 0; i < playersElement.ChildElementCount; i++)
                    {
                        IElement element = playersElement.Children[i];
                        if (!ulong.TryParse(element.Id, out ulong id))
                        {
                            skipped++;
                            continue;
                        }
                        string[] playerParts = element.TextContent.Trim().Split(' ');
                        players[i - skipped] = new(string.Join(' ', playerParts[1..]).Replace("&amp;", "&"), id, playerParts[0] switch
                        {
                            "🔘" => DeathState.Dead,
                            "🔵" => DeathState.NoVote,
                            _ => DeathState.Alive
                        });
                    }
                }
            }
            string[] parts = desc.Split('\n');
            string language = HttpUtility.HtmlDecode(string.Join(':', parts[0].Split(':')[1..]).Trim());
            string edition = HttpUtility.HtmlDecode(string.Join(':', parts[1].Split(':')[1..]).Trim());
            string phase = HttpUtility.HtmlDecode(string.Join(':', parts[2].Split(':')[1..]).Trim());
            if (storytellerCount <= 0)
            {
                storytellers = string.Join(':', parts[3].Split(':')[1..]).Trim().Split(',').Select(x => HttpUtility.HtmlDecode(x.Trim())).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            }
            int playersIndex = -1;
            int spectatorsIndex = -1;
            for (int i = 4; i < parts.Length; i++)
            {
                if (!char.IsDigit(parts[i].FirstOrDefault()))
                {
                    continue;
                }
                if (playersIndex >= 0)
                {
                    spectatorsIndex = i;
                    break;
                }
                playersIndex = i;
            }
            int lastPlayerLine = parts.Length - 2;
            if (playerCount <= 0 && playersIndex >= 0)
            {
                playerCount = int.Parse(parts[playersIndex].Split(' ').First()) - seatsOpen;
                players = new PlayerInfo[playerCount];
                int currentPlayer = 0;
                int checkingIndex = 0;
                for (int i = playersIndex + 1; i < lastPlayerLine; i++)
                {
                    string[] playersOnline = parts[i].Split(',');
                    for (int j = 0; j < playersOnline.Length; j++)
                    {
                        checkingIndex++;
                        string newPlayer = HttpUtility.HtmlDecode(playersOnline[j].Trim());
                        if (newPlayer.EndsWith("Seat " + checkingIndex))
                        {
                            continue;
                        }
                        else if (string.IsNullOrWhiteSpace(newPlayer))
                        {
                            checkingIndex--;
                            continue;
                        }
                        string[] playerParts = newPlayer.Split(' ');
                        players[currentPlayer] = new(string.Join(' ', playerParts[1..]), 0, playerParts[0] switch
                        {
                            "🔘" => DeathState.Dead,
                            "🔵" => DeathState.NoVote,
                            _ => DeathState.Alive
                        });
                        currentPlayer++;
                    }
                }
            }
            if (spectatorsIndex >= 0)
            {
                lastPlayerLine = spectatorsIndex - 1;
            }
            string[] spectators = [];
            if (spectatorsIndex >= 0)
            {
                spectators = parts[spectatorsIndex].Split(',').Select((x) => HttpUtility.HtmlDecode(x.Trim())).ToArray();
                spectators[0] = spectators[0].Split(':').Last().Trim();
            }
            return new(sessionName, language, edition, phase, storytellers ?? [], players ?? [], spectators);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong while getting data for session \"{arg0}\"!", sessionName);
        }
        return new(sessionName);
    }
    public override readonly string ToString()
    {
        return string.Join(", ", sessionId, language, edition, phase, storytellers.Length, players.Length, spectators.Length);
    }
}
internal readonly struct PlayerInfo(string name, ulong id, DeathState state = DeathState.Alive)
{
    public PlayerInfo() : this(string.Empty, 0) { }
    internal readonly string name = name;
    internal readonly ulong id = id;
    internal readonly DeathState state = state;
    internal readonly bool Empty => id == 0 && string.IsNullOrWhiteSpace(name);
    public override readonly string ToString()
    {
        return string.Join(' ', state switch
        {
            DeathState.Dead => "💀",
            DeathState.NoVote => "⚫",
            _ => "🌞"
        }, name);
    }
}
internal static class BOTCData
{
    internal static IReadOnlyCollection<string> Characters { get; private set; }
    internal static IReadOnlyCollection<string> CharacterIds { get; private set; }
    internal static IReadOnlyCollection<string> Scripts { get; private set; }
    internal static PeriodicTimer RefreshTimer { get; private set; }
    internal static async Task Initialize()
    {
        await GetData();
        RefreshTimer = new PeriodicTimer(TimeSpan.FromDays(7));
        _ = Task.Run(GetDataLoop);
    }
    internal static async Task GetDataLoop()
    {
        while (await RefreshTimer.WaitForNextTickAsync())
        {
            await GetData();
        }
    }
    internal static async Task GetData()
    {
        HttpRequestMessage request = null;
        HttpResponseMessage httpResponse = null;
        try
        {
            request = DeBUtils.DefaultRequest("data/nightsheet.json");
            httpResponse = await DeBOTCBot.ContentHTTP.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            if (!httpResponse.IsSuccessStatusCode)
            {
                DeBOTCBot.Logger.LogError("Failed to get BOTC Night Order data! HTTP Response: {arg0}", httpResponse.StatusCode);
                return;
            }
            JsonElement sheets = await httpResponse.Content.ReadFromJsonAsync<JsonElement>(DeBUtils.SerializerOptions);
            await DataStorage.SetAllFirstOrder(sheets.GetPropertyStringArray("firstNight"));
            await DataStorage.SetAllOtherOrder(sheets.GetPropertyStringArray("otherNight"));
            request = DeBUtils.DefaultRequest("data/jinxes.json");
            httpResponse = await DeBOTCBot.ContentHTTP.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            if (!httpResponse.IsSuccessStatusCode)
            {
                DeBOTCBot.Logger.LogError("Failed to get BOTC Jinxes data! HTTP Response: {arg0}", httpResponse.StatusCode);
                return;
            }
            Dictionary<string, Jinx[]> jinxes = (await httpResponse.Content.ReadFromJsonAsync<JsonElement[]>(DeBUtils.SerializerOptions)).ToDictionary(x => x.GetPropertyString("id"), y => (Jinx[])[..y.GetProperty("jinx").EnumerateArray().Select(z => new Jinx(z.GetPropertyString("id"), z.GetPropertyString("reason")))]);
            request = DeBUtils.DefaultRequest("data/roles.json");
            httpResponse = await DeBOTCBot.ContentHTTP.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            if (!httpResponse.IsSuccessStatusCode)
            {
                DeBOTCBot.Logger.LogError("Failed to get BOTC Roles data! HTTP Response: {arg0}", httpResponse.StatusCode);
                return;
            }
            Character[] characters = await httpResponse.Content.ReadFromJsonAsync<Character[]>(DeBUtils.SerializerOptions);
            for (int i = 0; i < characters.Length; i++)
            {
                Character character = characters[i];
                if (jinxes.TryGetValue(character.Id, out Jinx[] characterJinxes))
                {
                    character.Jinxes = characterJinxes;
                }
                StringBuilder builder = new StringBuilder(DeBOTCBot.ContentHTTP.BaseAddress.AbsoluteUri).Append("characters/").Append(character.Edition).Append('/').Append(character.Id);
                string baseCharacterString = builder.ToString();
                Alignment baseAlignment = character.Team.DefaultAlignment();
                character.Images = baseAlignment switch
                {
                    Alignment.Either =>
                    [
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append(".webp").ToString()),
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append("_g.webp").ToString()),
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append("_e.webp").ToString())
                    ],
                    Alignment.Good =>
                    [
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append("_g.webp").ToString()),
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append("_e.webp").ToString())
                    ],
                    Alignment.Evil =>
                    [
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append("_e.webp").ToString()),
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append("_g.webp").ToString())
                    ],
                    _ =>
                    [
                        DeBUtils.UriCreate(builder.Clear().Append(baseCharacterString).Append(".webp").ToString())
                    ]
                };
                await DataStorage.SetCharacterData(character);
            }
            await DataStorage.PropogateJinxes();
            await GenerateVanillaScripts(characters);
            Scripts = Array.AsReadOnly([..await DataStorage.GetScriptNames()]);
            Characters = Array.AsReadOnly([..await DataStorage.GetCharacterNames()]);
            CharacterIds = Array.AsReadOnly([..await DataStorage.GetCharacterIds()]);
        }
        catch (Exception exception)
        {
            DeBOTCBot.Logger.LogError(exception, "Something went wrong while getting BOTC data!");
        }
        finally
        {
            request?.Dispose();
            httpResponse?.Dispose();
        }
    }
    internal static async Task GenerateVanillaScripts(IEnumerable<Character> characters)
    {
        string[] baseScripts = await DataStorage.GetEditions();
        for (int i = 0; i < baseScripts.Length; i++)
        {
            string edition = baseScripts[i];
            string wikiPage = edition switch
            {
                "tb" => "Trouble_Brewing",
                "snv" => "Sects_%26_Violets",
                "bmr" => "Bad_Moon_Rising",
                "carousel" => string.Empty,
                _ => null
            };
            if (wikiPage == string.Empty)
            {
                continue;
            }
            if (wikiPage == null)
            {
                DeBOTCBot.Logger.LogError("Edition \"{arg0}\" found but has not been set up for the app!", edition);
                continue;
            }
            if (await DataStorage.SetScript(new(new(edition, wikiPage.Replace('_', ' ').Replace("%26", "&"), "https://release.botc.app/resources/editions/" + edition + "/logo.webp", "https://wiki.bloodontheclocktower.com/" + wikiPage), characters.Where(x => x.Edition == edition).Select(x => x.Id))))
            {
                continue;
            }
            DeBOTCBot.Logger.LogError("Unable to add script \"{arg0}\"!", edition);
        }
    }
    internal static async Task<Stream> WriteScriptJson(ScriptFull script)
    {
        MemoryStream file = new();
        try
        {
            await JsonSerializer.SerializeAsync(file, script, DeBUtils.SerializerOptions);
        }
        catch
        {
            await file.DisposeAsync();
            throw;
        }
        return file;
    }
    internal static async Task<ScriptFull> GetScriptJson(Stream json, bool disposeStream = true)
    {
        ScriptFull result = null;
        try
        {
            result = await JsonSerializer.DeserializeAsync<ScriptFull>(json, DeBUtils.SerializerOptions);
        }
        catch
        {
            throw;
        }
        finally
        {
            if (disposeStream && json != null)
            {
                await json.DisposeAsync();
            }
        }
        return result;
    }
}