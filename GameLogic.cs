using System.Data;
using System.Text.Json.Serialization;
namespace DeBOTCBot
{
    public enum CharacterType
    {
        Demon,
        Minion,
        Outsider,
        Townsfolk,
        Traveller,
        Fabled,
        Loric
    }
    public class ScriptJSONPart
    {
        [JsonConstructor]
        public ScriptJSONPart(string id)
        {
            this.id = id;
        }
        public string id;
    }
    public class ScriptJSONInfo : ScriptJSONPart
    {
        public ScriptJSONInfo(string name, string author, string logo, bool hide, string background, string almanac, IEnumerable<string> bootlegger, IEnumerable<string> firstOrder, IEnumerable<string> otherOrder) : base("_meta")
        {
            this.name = name;
            this.author = author;
            this.logo = logo;
            hideTitle = hide;
            this.background = background;
            this.almanac = almanac;
            if (bootlegger != null)
            {
                this.bootlegger = bootlegger.ToArray();
            }
            else
            {
                this.bootlegger = null;
            }
            if (firstOrder != null)
            {
                this.firstOrder = firstOrder.ToArray();
            }
            else
            {
                this.firstOrder = null;
            }
            if (otherOrder != null)
            {
                this.otherOrder = otherOrder.ToArray();
            }
            else
            {
                this.otherOrder = null;
            }
        }
        [JsonConstructor]
        public ScriptJSONInfo(string id, string name, string author, string logo, bool hideTitle, string background, string almanac, string[] bootlegger, string[] firstOrder, string[] otherOrder) : base(id)
        {
            this.name = name;
            this.author = author;
            this.logo = logo;
            this.hideTitle = hideTitle;
            this.background = background;
            this.almanac = almanac;
            this.bootlegger = bootlegger;
            this.firstOrder = firstOrder;
            this.otherOrder = otherOrder;
        }
        public string name;
        public string author;
        public string logo;
        public bool hideTitle;
        public string background;
        public string almanac;
        public string[] bootlegger;
        public string[] firstOrder;
        public string[] otherOrder;
        public static ScriptJSONInfo Create(ScriptInfo script)
        {
            return Create(script.name, script.author, script.logoLink, script.hideTitle, script.backgroundLink, script.almanacLink, script.bootlegger, script.firstOrder, script.otherOrder);
        }
        public static ScriptJSONInfo Create(string name, string author = null, string logo = null, bool hideTitle = false, string background = null, string almanac = null, IEnumerable<string> bootlegger = null, IEnumerable<string> firstOrder = null, IEnumerable<string> otherOrder = null)
        {
            UriCreationOptions options = new();
            if (Uri.TryCreate(background, options, out Uri newURI))
            {
                background = newURI.AbsoluteUri;
            }
            if (Uri.TryCreate(almanac, options, out newURI))
            {
                almanac = newURI.AbsoluteUri;
            }
            if (Uri.TryCreate(logo, options, out newURI))
            {
                logo = newURI.AbsoluteUri;
            }
            return new ScriptJSONInfo(name.Truncate(50), author.Truncate(50), logo, hideTitle, background, almanac, bootlegger.NullIfEmpty().Truncate(10), firstOrder.NullIfEmpty().Truncate(30), otherOrder.NullIfEmpty().Truncate(30));
        }
    }
    public class ScriptJSONToken : ScriptJSONPart
    {
        [JsonConstructor]
        public ScriptJSONToken(string id) : base(id) { }
        public static ScriptJSONToken Create(Token token)
        {
            return Create(token.id);
        }
        public static ScriptJSONToken Create(string id)
        {
            return new ScriptJSONToken(id.Truncate(20));
        }
    }
    public class ScriptJSONCustomToken : ScriptJSONToken
    {
        public ScriptJSONCustomToken(string id, string name, string team, string ability, string edition, IEnumerable<string> images, string flavour, int first, string firstDesc, int other, string otherDesc, IEnumerable<string> remindersLocal, IEnumerable<string> remindersGlobal, bool setup, IEnumerable<Jinx> jinxes, IEnumerable<CharacterIntegration> integration) : base(id)
        {
            this.id = id;
            this.name = name;
            if (images != null)
            {
                image = images.ToArray();
            }
            else
            {
                image = null;
            }
            this.team = team;
            this.edition = edition;
            this.ability = ability;
            flavor = flavour;
            firstNight = first;
            firstNightReminder = firstDesc;
            otherNight = other;
            otherNightReminder = otherDesc;
            if (remindersLocal != null)
            {
                reminders = remindersLocal.ToArray();
            }
            else
            {
                reminders = null;
            }
            if (remindersGlobal != null)
            {
                this.remindersGlobal = remindersGlobal.ToArray();
            }
            else
            {
                this.remindersGlobal = null;
            }
            this.setup = setup;
            if (jinxes != null)
            {
                this.jinxes = jinxes.ToArray();
            }
            else
            {
                this.jinxes = null;
            }
            if (integration != null)
            {
                special = integration.ToArray();
            }
            else
            {
                special = null;
            }
        }
        [JsonConstructor]
        public ScriptJSONCustomToken(string id, string name, string[] image, string team, string edition, string ability, string flavor, int firstNight, string firstNightReminder, int otherNight, string otherNightReminder, string[] reminders, string[] remindersGlobal, bool setup, Jinx[] jinxes, CharacterIntegration[] special) : base(id)
        {
            this.id = id;
            this.name = name;
            this.image = image;
            this.team = team;
            this.edition = edition;
            this.ability = ability;
            this.flavor = flavor;
            this.firstNight = firstNight;
            this.firstNightReminder = firstNightReminder;
            this.otherNight = otherNight;
            this.otherNightReminder = otherNightReminder;
            this.reminders = reminders;
            this.remindersGlobal = remindersGlobal;
            this.setup = setup;
            this.jinxes = jinxes;
            this.special = special;
        }
        public string name;
        public string[] image;
        public string team;
        public string edition;
        public string ability;
        public string flavor;
        public int firstNight;
        public string firstNightReminder;
        public int otherNight;
        public string otherNightReminder;
        public string[] reminders;
        public string[] remindersGlobal;
        public bool setup;
        public Jinx[] jinxes;
        public CharacterIntegration[] special;
        public static ScriptJSONCustomToken Create(CustomToken token)
        {
            return Create(token.id, token.characterName, token.characterType, token.description, token.images, token.gameEdition, token.flavourText, token.firstOrder, token.firstReminder, token.otherOrder, token.otherReminder, token.remindersLocal, token.remindersGlobal, token.useInSetup, token.jinxes, token.specialAbilities);
        }
        public static ScriptJSONCustomToken Create(string id, string name, CharacterType team, string ability, IEnumerable<string> images = null, string edition = null, string flavour = null, int firstNight = 0, string firstNightRemind = null, int otherNight = 0, string otherNightRemind = null, IEnumerable<string> remindersLocal = null, IEnumerable<string> remindersGlobal = null, bool setup = false, IEnumerable<Jinx> jinxes = null, IEnumerable<CharacterIntegration> integrations = null)
        {
            id = id.Truncate(50);
            name = name.Truncate(30);
            ability = ability.Truncate(250);
            edition = edition.Truncate(50);
            flavour = flavour.Truncate(500);
            if (firstNight < 0)
            {
                firstNight = 0;
            }
            if (otherNight < 0)
            {
                otherNight = 0;
            }
            remindersLocal = remindersLocal.NullIfEmpty();
            if (remindersLocal is not null)
            {
                remindersLocal = remindersLocal.Truncate(20);
                string[] newElements = [..remindersLocal];
                for (int i = 0; i < newElements.Length; i++)
                {
                    newElements[i] = newElements[i].Truncate(30);
                }
                remindersLocal = newElements;
            }
            remindersGlobal = remindersGlobal.NullIfEmpty();
            if (remindersGlobal is not null)
            {
                remindersGlobal = remindersGlobal.Truncate(20);
                string[] newElements = [..remindersGlobal];
                for (int i = 0; i < newElements.Length; i++)
                {
                    newElements[i] = newElements[i].Truncate(30);
                }
                remindersGlobal = newElements;
            }
            jinxes = jinxes.NullIfEmpty();
            integrations = integrations.NullIfEmpty();
            images = images.NullIfEmpty();
            if (images is not null)
            {
                string[] imagesArray = images.ToArray();
                UriCreationOptions options = new();
                for (int i = 0; i < imagesArray.Length; i++)
                {
                    Uri.TryCreate(imagesArray[i], options, out Uri newURI);
                    if (newURI is null)
                    {
                        imagesArray = null;
                        break;
                    }
                    imagesArray[i] = newURI.AbsoluteUri;
                }
                images = imagesArray;
            }
            return new ScriptJSONCustomToken(id, name, team.ToString().ToLower(), ability, edition, images, flavour, firstNight, firstNightRemind, otherNight, otherNightRemind, remindersLocal, remindersGlobal, setup, jinxes, integrations);
        }
    }
    public class Jinx
    {
        [JsonConstructor]
        public Jinx(string id, string reason)
        {
            this.id = id;
            this.reason = reason;
        }
        public string id;
        public string reason;
        public static Jinx Create(string id, string reason)
        {
            return new Jinx(id.Truncate(50), reason.Truncate(500));
        }
    }
    public class CharacterIntegration
    {
        [JsonConstructor]
        public CharacterIntegration(string name, string type, object value, string time, string global)
        {
            this.name = name;
            this.type = type;
            this.value = value;
            this.time = time;
            this.global = global;
        }
        public string type;
        public string name;
        public object value;
        public string time;
        public string global;
        public static CharacterIntegration Create(SpecialAbilityName name, SpecialAbilityType type, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            if (value is string)
            {
                value = (value as string).Truncate(50);
            }
            else if (value is not int)
            {
                value = null;
            }
            string nameString = name.ToString();
            for (int i = 0; i < nameString.Length; i++)
            {
                if (Char.IsUpper(nameString[i]))
                {
                    nameString = nameString.Replace($"{nameString[i]}", $"-{Char.ToLower(nameString[i])}");
                    break;
                }
            }
            string returnTime = null;
            string returnGlobal = null;
            if (time != GameTime.none)
            {
                returnTime = time.ToString();
            }
            if (global != GlobalAbility.none)
            {
                returnGlobal = global.ToString();
            }
            return new CharacterIntegration(nameString, type.ToString(), value, returnTime, returnGlobal);
        }
    }
    public enum SpecialAbilityName
    {
        grimoire,
        pointing,
        ghostVotes,
        distributeRoles,
        bagDisabled,
        bagDuplicate,
        multiplier,
        hidden,
        replaceCharacter,
        player,
        card,
        openEyes
    }
    public enum GameTime
    {
        none,
        pregame,
        day,
        night,
        firstNight,
        firstDay,
        otherNight,
        otherDay
    }
    public enum SpecialAbilityType
    {
        selection,
        ability,
        signal,
        vote,
        reveal,
        player
    }
    public enum GlobalAbility
    {
        none,
        townsfolk,
        outsider,
        minion,
        demon,
        traveller,
        dead
    }
    public class Range2D
    {
        public int min;
        public int max;
        public bool onlyMinMax;
        public Range2D(int minAndMax)
        {
            min = minAndMax;
            max = minAndMax;
            onlyMinMax = true;
        }
        [JsonConstructor]
        public Range2D(int min = 0, int max = 0, bool onlyMinMax = false)
        {
            this.min = min;
            this.max = max;
            this.onlyMinMax = onlyMinMax;
        }
    }
    public class TypeRanges
    {
        public Range2D[] tokensToAdd;
        public TypeRanges(Range2D demons = default, Range2D minions = default, Range2D outsiders = default, Range2D townsfolks = default)
        {
            demons ??= new();
            minions ??= new();
            outsiders ??= new();
            townsfolks ??= new();
            tokensToAdd = [demons, minions, outsiders, townsfolks];
        }
        [JsonConstructor]
        public TypeRanges(Range2D[] tokensToAdd)
        {
            this.tokensToAdd = tokensToAdd;
        }
    }
    public class Token
    {
        public string id;
        public string characterName;
        public CharacterType characterType;
        public TypeRanges typesToAdd;
        public string[] characterToAdd;
        public string[] forbiddenPair;
        public CharacterType[] neighbourGuarantees;
        public string description;
        public int firstOrder;
        public int otherOrder;
        public string imageURL;
        public Token(string id, string name, TypeRanges addingTypes = null, string[] addingCharacters = null, string[] removingCharacters = null, CharacterType[] neighbours = null, string desc = "", string url = "")
        {
            this.id = id;
            characterName = name;
            addingTypes ??= new();
            typesToAdd = addingTypes;
            characterToAdd = addingCharacters;
            forbiddenPair = removingCharacters;
            neighbourGuarantees = neighbours;
            neighbourGuarantees ??= [];
            if (neighbourGuarantees.Length > 2)
            {
                neighbourGuarantees = [neighbourGuarantees[0], neighbourGuarantees[1]];
            }
            description = desc;
            firstOrder = BOTCCharacters.GetNightOrder(characterName, true);
            otherOrder = BOTCCharacters.GetNightOrder(characterName, false);
            imageURL = $"https://wiki.bloodontheclocktower.com/images/{url}.png";
        }
        [JsonConstructor]
        public Token(string id, string characterName, CharacterType characterType, TypeRanges typesToAdd, string[] characterToAdd, string[] forbiddenPair, CharacterType[] neighbourGuarantees, string description, int firstOrder, int otherOrder, string imageURL)
        {
            this.id = id;
            this.characterName = characterName;
            this.characterType = characterType;
            this.typesToAdd = typesToAdd;
            this.characterToAdd = characterToAdd;
            this.forbiddenPair = forbiddenPair;
            this.neighbourGuarantees = neighbourGuarantees;
            this.description = description;
            this.firstOrder = firstOrder;
            this.otherOrder = otherOrder;
            this.imageURL = imageURL;
        }
    }
    public class CustomToken : Token
    {
        public List<string> images;
        public string gameEdition;
        public string flavourText;
        public string firstReminder;
        public string otherReminder;
        public List<string> remindersLocal;
        public List<string> remindersGlobal;
        public bool useInSetup;
        public List<Jinx> jinxes;
        public List<CharacterIntegration> specialAbilities;
        public bool NewImage(string newLink)
        {
            return InsertImageAt(images.Count - 1, newLink);
        }
        public bool EditImage(int index, string newLink)
        {
            if (index < 0 || index >= images.Count)
            {
                return false;
            }
            index = Math.Clamp(index, 0, images.Count - 1);
            if (!Uri.TryCreate(newLink, new UriCreationOptions(), out Uri newURI))
            {
                return false;
            }
            images[index] = newURI.AbsoluteUri;
            return true;
        }
        public bool InsertImageAt(int index, string newLink)
        {
            if (index < 0 || index >= images.Count)
            {
                return false;
            }
            if (!Uri.TryCreate(newLink, new UriCreationOptions(), out Uri newURI))
            {
                return false;
            }
            images.Insert(index, newURI.AbsoluteUri);
            return true;
        }
        public bool RemoveImageAt(int index)
        {
            if (index < 0 || index >= images.Count)
            {
                return false;
            }
            images.RemoveAt(index);
            return true;
        }
        public bool NewLocalReminder(string newReminder)
        {
            return InsertLocalReminderAt(remindersLocal.Count - 1, newReminder);
        }
        public bool EditLocalReminder(int index, string newReminder)
        {
            if (index < 0 || index >= remindersLocal.Count)
            {
                return false;
            }
            remindersLocal[index] = newReminder;
            return true;
        }
        public bool InsertLocalReminderAt(int index, string newReminder)
        {
            if (index < 0 || index >= remindersLocal.Count)
            {
                return false;
            }
            remindersLocal.Insert(index, newReminder);
            return true;
        }
        public bool RemoveLocalReminderAt(int index)
        {
            if (index < 0 || index >= remindersLocal.Count)
            {
                return false;
            }
            remindersLocal.RemoveAt(index);
            return true;
        }
        public bool NewGlobalReminder(string newReminder)
        {
            return InsertGlobalReminderAt(remindersGlobal.Count - 1, newReminder);
        }
        public bool EditGlobalReminder(int index, string newReminder)
        {
            if (index < 0 || index >= remindersGlobal.Count)
            {
                return false;
            }
            remindersGlobal[index] = newReminder;
            return true;
        }
        public bool InsertGlobalReminderAt(int index, string newReminder)
        {
            if (index < 0 || index >= remindersGlobal.Count)
            {
                return false;
            }
            remindersGlobal.Insert(index, newReminder);
            return true;
        }
        public bool RemoveGlobalReminderAt(int index)
        {
            if (index < 0 || index >= remindersGlobal.Count)
            {
                return false;
            }
            remindersGlobal.RemoveAt(index);
            return true;
        }
        public bool NewJinx(string characterID, string reason)
        {
            return InsertJinxAt(jinxes.Count - 1, Jinx.Create(characterID, reason));
        }
        public bool EditJinx(int index, string newID = null, string newReason = null)
        {
            if (index < 0 || index >= jinxes.Count)
            {
                return false;
            }
            newID ??= jinxes[index].id;
            newReason ??= jinxes[index].reason;
            jinxes[index] = Jinx.Create(newID, newReason);
            return true;
        }
        public bool EditJinx(string id, string newID = null, string newReason = null)
        {
            Jinx target = jinxes.Where((x) => x.id == id).FirstOrDefault();
            if (target == null)
            {
                return false;
            }
            return EditJinx(jinxes.IndexOf(target), newID, newReason);
        }
        public bool InsertJinxAt(int index, Jinx jinx)
        {
            if (index < 0 || index >= jinxes.Count)
            {
                return false;
            }
            jinxes.Insert(index, jinx);
            return true;
        }
        public bool InsertJinxAt(int index, string id, string reason)
        {
            return InsertJinxAt(index, Jinx.Create(id, reason));
        }
        public bool RemoveJinxAt(int index)
        {
            if (index < 0 || index >= jinxes.Count)
            {
                return false;
            }
            jinxes.RemoveAt(index);
            return true;
        }
        public bool NewIntegration(SpecialAbilityName name, SpecialAbilityType type, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            return InsertIntegrationAt(specialAbilities.Count - 1, name, type, value, time, global);
        }
        public bool NewIntegration(CharacterIntegration ability)
        {
            return InsertIntegrationAt(specialAbilities.Count - 1, ability);
        }
        public bool EditIntegration(int index, SpecialAbilityName newName, SpecialAbilityType newType, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            if (index < 0 || index >= specialAbilities.Count)
            {
                return false;
            }
            specialAbilities[index] = CharacterIntegration.Create(newName, newType, value, time, global);
            return true;
        }
        public bool InsertIntegrationAt(int index, CharacterIntegration ability)
        {
            if (index < 0 || index >= specialAbilities.Count)
            {
                return false;
            }
            specialAbilities.Insert(index, ability);
            return true;
        }
        public bool InsertIntegrationAt(int index, SpecialAbilityName name, SpecialAbilityType type, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            return InsertIntegrationAt(index, CharacterIntegration.Create(name, type, value, time, global));
        }
        public bool RemoveIntegrationAt(int index)
        {
            if (index < 0 || index >= specialAbilities.Count)
            {
                return false;
            }
            specialAbilities.RemoveAt(index);
            return true;
        }
        [JsonConstructor]
        public CustomToken(string id, string characterName, CharacterType characterType, TypeRanges typesToAdd, string[] characterToAdd, string[] forbiddenPair, CharacterType[] neighbourGuarantees, string description, int firstOrder, int otherOrder, string imageURL, List<string> images, string gameEdition, string flavourText, string firstReminder, string otherReminder, List<string> remindersLocal, List<string> remindersGlobal, bool useInSetup, List<Jinx> jinxes, List<CharacterIntegration> specialAbilities) : base(id, characterName, characterType, typesToAdd, characterToAdd, forbiddenPair, neighbourGuarantees, description, firstOrder, otherOrder, imageURL)
        {
            this.gameEdition = gameEdition;
            this.flavourText = flavourText;
            this.firstReminder = firstReminder;
            this.otherReminder = otherReminder;
            this.remindersLocal = remindersLocal;
            this.remindersGlobal = remindersGlobal;
            this.useInSetup = useInSetup;
            this.jinxes = jinxes;
            this.specialAbilities = specialAbilities;
        }
        public CustomToken(string id, string name, TypeRanges addingTypes = null, string[] addingCharacters = null, string[] removingCharacters = null, CharacterType[] neighbours = null, string desc = "", string url = "", string edition = null, string flavour = null, bool setup = false, string first = null, string other = null) : base(id, name, addingTypes, addingCharacters, removingCharacters, neighbours, desc, url)
        {
            images = [];
            gameEdition = edition;
            flavourText = flavour;
            firstReminder = first;
            otherReminder = other;
            remindersLocal = [];
            remindersGlobal = [];
            useInSetup = setup;
            jinxes = [];
            specialAbilities = [];
        }
        public static CustomToken Create(ScriptJSONCustomToken json)
        {
            CharacterType type;
            try
            {
                type = Enum.Parse<CharacterType>(json.team, true);
            }
            catch
            {
                type = CharacterType.Townsfolk;
            }
            string url = null;
            if (json.image != null && json.image.Length >= 1)
            {
                url = json.image[0];
            }
            return new(json.id, json.name, type, null, null, null, null, json.ability, json.firstNight, json.otherNight, url, [..json.image], json.edition, json.flavor, json.firstNightReminder, json.otherNightReminder, [..json.reminders], [..json.remindersGlobal], json.setup, [..json.jinxes], [..json.special]);
        }
    }
    public class ScriptInfo
    {
        [JsonConstructor]
        public ScriptInfo(string name, string author, string logoLink, bool hideTitle, string backgroundLink, string almanacLink, List<string> bootlegger, List<string> firstOrder, List<string> otherOrder, List<string> AllTokenNames)
        {
            this.name = name;
            this.author = author;
            this.logoLink = logoLink;
            this.hideTitle = hideTitle;
            this.backgroundLink = backgroundLink;
            this.almanacLink = almanacLink;
            this.bootlegger = bootlegger;
            this.firstOrder = firstOrder;
            this.otherOrder = otherOrder;
            deserializedList = AllTokenNames;
        }
        [JsonIgnore]
        public ServerInfo info;
        public string name;
        public string author;
        public string logoLink;
        public bool hideTitle;
        public string backgroundLink;
        public string almanacLink;
        public List<string> bootlegger = [];
        public List<string> firstOrder = [];
        public List<string> otherOrder = [];
        [JsonIgnore]
        public List<string> deserializedList;
        [JsonIgnore]
        public Dictionary<CharacterType, Dictionary<string, Token>> tokens = new()
        {
            [CharacterType.Demon] = [],
            [CharacterType.Minion] = [],
            [CharacterType.Outsider] = [],
            [CharacterType.Townsfolk] = [],
            [CharacterType.Traveller] = [],
            [CharacterType.Fabled] = [],
            [CharacterType.Loric] = []
        };
        [JsonIgnore]
        public Dictionary<string, Token> AllTokens => new Dictionary<string, Token>().Merge([..tokens.Values]);
        [JsonPropertyName("tokens")]
        public List<string> AllTokenNames => [..AllTokens.Keys];
        public ScriptInfo(ServerInfo info, IEnumerable<string> tokens, IEnumerable<CustomToken> custom = null, string name = "New Script", string author = "Anonymous", bool hide = false)
        {
            this.info = info;
            this.name = name;
            this.author = author;
            hideTitle = hide;
            foreach (CharacterType type in BOTCCharacters.types)
            {
                this.tokens[type] = this.tokens[type].Merge(BOTCCharacters.tokens[type].Where((x) => tokens.Contains(x.Key)).ToDictionary());
            }
            if (custom != null)
            {
                foreach (CustomToken customToken in custom)
                {
                    this.tokens[customToken.characterType].Add(customToken.characterName, customToken);
                }
            }
        }
        public void OverrideTokens(IEnumerable<string> tokens)
        {
            foreach (CharacterType type in BOTCCharacters.types)
            {
                this.tokens[type].Clear();
                foreach (string tokenString in tokens)
                {
                    if (!BOTCCharacters.tokens[type].TryGetValue(tokenString, out Token token))
                    {
                        if (info.botcGame.customTokens[type].TryGetValue(tokenString, out CustomToken customToken))
                        {
                            token = customToken;
                        }
                    }
                    if (token != null)
                    {
                        this.tokens[type].Add(token.characterName, token);
                    }
                }
            }
        }
        public static ScriptInfo Create(ServerInfo info, ScriptJSONInfo json, IEnumerable<string> tokens, IEnumerable<CustomToken> custom)
        {
            ScriptInfo newScript = new(info, tokens, custom, json.name, json.author, json.hideTitle)
            {
                logoLink = json.logo,
                backgroundLink = json.background,
                almanacLink = json.almanac                
            };
            if (json.bootlegger != null)
            {
                newScript.bootlegger = [..json.bootlegger];
            }
            else
            {
                newScript.bootlegger = null;
            }
            if (json.firstOrder != null)
            {
                newScript.firstOrder = [..json.firstOrder];
            }
            else
            {
                newScript.firstOrder = null;
            }
            if (json.otherOrder != null)
            {
                newScript.otherOrder = [..json.otherOrder];
            }
            else
            {
                newScript.otherOrder = null;
            }
            return newScript;
        }
    }
    public class BOTCCharacters
    {
        public static readonly CharacterType[] types = Enum.GetValues<CharacterType>();
        public static readonly List<(string, string)> firstNightOrder = GenerateNightOrder(true);
        public static readonly List<(string, string)> otherNightOrder = GenerateNightOrder(false);
        public static readonly Dictionary<CharacterType, Dictionary<string, Token>> tokens = new()
        {
            [CharacterType.Demon] = GenerateDemons(),
            [CharacterType.Minion] = GenerateMinions(),
            [CharacterType.Outsider] = GenerateOutsiders(),
            [CharacterType.Townsfolk] = GenerateTownsfolks(),
            [CharacterType.Traveller] = [],
            [CharacterType.Fabled] = [],
            [CharacterType.Loric] = []
        };
        public static readonly Dictionary<string, Token> goodTokens = tokens[CharacterType.Outsider].Merge(tokens[CharacterType.Townsfolk]);
        public static readonly Dictionary<string, Token> evilTokens = tokens[CharacterType.Demon].Merge(tokens[CharacterType.Minion]);
        public static readonly Dictionary<string, Token> allTokens = goodTokens.Merge(evilTokens);
        public ServerInfo info;
        public Dictionary<string, ScriptInfo> scripts = [];
        public Dictionary<CharacterType, Dictionary<string, CustomToken>> customTokens = new()
        {
            [CharacterType.Demon] = [],
            [CharacterType.Minion] = [],
            [CharacterType.Outsider] = [],
            [CharacterType.Townsfolk] = [],
            [CharacterType.Traveller] = [],
            [CharacterType.Fabled] = [],
            [CharacterType.Loric] = []
        };
        public Dictionary<string, string> idToName = [];
        public void Initialize(ServerInfo newInfo = null)
        {
            if (newInfo != null)
            {
                info = newInfo;
            }
            if (scripts == null || (scripts != null && scripts.Count == 0))
            {
                info?.Log("Making default BOTC scripts");
                scripts.Add("Trouble Brewing", new ScriptInfo(info, ["washerwoman", "librarian", "investigator", "chef", "empath", "fortuneteller", "undertaker", "monk", "ravenkeeper", "virgin", "slayer", "soldier", "mayor", "butler", "drunk", "recluse", "saint", "poisoner", "spy", "scarlet Woman", "baron", "imp"], name: "Trouble Brewing", author: "The Pandemonium Institute"));
                scripts.Add("Sects & Violets", new ScriptInfo(info, ["clockmaker", "dreamer", "snakecharmer", "mathematician", "flowergirl", "towncrier", "oracle", "savant", "seamstress", "philosopher", "artist", "juggler", "sage", "mutant", "sweetheart", "barber", "klutz", "eviltwin", "witch", "cerenovus", "pithag", "fanggu", "vigormortis", "nodashii", "vortox"], name: "Sects & Violets", author: "The Pandemonium Institute"));
                scripts.Add("Bad Moon Rising", new ScriptInfo(info, ["grandmother", "sailor", "chambermaid", "exorcist", "innkeeper", "gambler", "gossip", "courtier", "professor", "minstrel", "tealady", "pacifist", "fool", "goon", "lunatic", "tinker", "moonchild", "godfather", "devilsadvocate", "assassin", "mastermind", "zombuul", "pukka", "shabaloth", "po"], name: "Bad Moon Rising", author: "The Pandemonium Institute"));
            }
            else
            {
                foreach (KeyValuePair<string, ScriptInfo> pair in scripts)
                {
                    ScriptInfo script = pair.Value;
                    script.info = info;
                    if (script.deserializedList != null)
                    {
                        script.OverrideTokens(script.deserializedList);
                    }
                    script.deserializedList = null;
                }
            }
        }
        public static List<(string, string)> GenerateNightOrder(bool first)
        {
            List<(string, string)> nightOrder = [];
            if (first)
            {
                nightOrder.Add(("Lord of Typhon", "The Lord of Typhon's neighbours seperately learn that they are minions and learn their roles"));
                nightOrder.Add(("Kazali", "Kazali chooses as many players as the grimoire allows to become a minion of their choice"));
                nightOrder.Add(("Boffin", "Boffin and the demon learn which ability the demon gains"));
                nightOrder.Add(("Philosopher", "Once per game, Philosopher chooses a character and gains its ability. If the chosen character is in play, it becomes drunk"));
                nightOrder.Add(("Alchemist", "Alchemist learns what their minion ability is"));
                nightOrder.Add(("Poppy Grower", "When the demon wakes, they do not learn who the minions are"));
                nightOrder.Add(("Yaggababble", "Yaggababble learns their secret phrase"));
                nightOrder.Add(("Magician", "Minions are shown both Magician and the demon to be their demon, and the demon is additionally shown Magician as one of their minions. This is done instead of minions and the demon learning their teammates"));
                nightOrder.Add(("Minion Info", "If the game has 7 or more players, Minions learn who other Minions are and who Demon is"));
                nightOrder.Add(("Snitch", "Each minion seperately learns 3 bluffs"));
                nightOrder.Add(("Lunatic", "The real demon learns who Lunatic is"));
                nightOrder.Add(("Summoner", "Summoner learns 3 bluffs"));
                nightOrder.Add(("Demon Info", "If the game has 7 or more players, Demon learns who the Minions are and learns 3 not-in-play characters from the script"));
                nightOrder.Add(("King", "The demon learns who King is"));
                nightOrder.Add(("Sailor", "Sailor chooses a player. Either Sailor or the chosen player are drunk until the next night"));
                nightOrder.Add(("Marionette", "The demon learns who the Marionette is"));
                nightOrder.Add(("Engineer", "Once per game, Engineer chooses a demon to change the demon to, and chooses minions for the minions to become"));
                nightOrder.Add(("Preacher", "Preacher chooses a player. If the chosen player is a minion, the minion's ability stops working and the minion learn this"));
                nightOrder.Add(("Lil' Monsta", "Minions choose which minion holds Lil' Monsta"));
                nightOrder.Add(("Lleech", "Lleech chooses a player to poison and become their host"));
                nightOrder.Add(("Xaan", "Note how many outsiders are in play"));
                nightOrder.Add(("Poisoner", "Poisoner chooses a player to be poisoned today"));
                nightOrder.Add(("Widow", "Widow sees the grimoire and chooses a player to poison. The storyteller chooses a good player to learn the Widow is in play"));
                nightOrder.Add(("Courtier", "Once per game, Courtier chooses a character, this character is drunk for the next 3 days"));
                nightOrder.Add(("Wizard", "Once per game, Wizard may make a wish"));
                nightOrder.Add(("Snake Charmer", "Snake Charmer chooses an alive player. If the chosen player is the demon, the demon and Snake Charmer swap characters and alignments, then the new Snake Charmer is poisoned"));
                nightOrder.Add(("Godfather", "Godfather learns which outsiders are in play"));
                nightOrder.Add(("Organ Grinder", "Organ Grinder chooses whether or not to be drunk the following day"));
                nightOrder.Add(("Devil's Advocate", "Devil's Advocate chooses a living player to protect from execution tomorrow"));
                nightOrder.Add(("Evil Twin", "Both twins learn who eachother are, including roles"));
                nightOrder.Add(("Witch", "Witch chooses a player, if the chosen player nominates the following day, they die"));
                nightOrder.Add(("Cerenovus", "Cerenovus chooses a player to be \"mad\" that they are another character tomorrow"));
                nightOrder.Add(("Fearmonger", "Fearmonger chooses a player, if they nominate and execute them, the chosen player's team loses"));
                nightOrder.Add(("Harpy", "Harpy chooses a player to be \"mad\" that another player is evil"));
                nightOrder.Add(("Mezepheles", "Mezepheles learns their secret phrase"));
                nightOrder.Add(("Pukka", "Pukka chooses a player to poison, their choice dies a day later"));
                nightOrder.Add(("Pixie", "Pixie learns an in-play character to be \"mad\" about being"));
                nightOrder.Add(("Huntsman", "Once per game, Huntsman chooses a player. If the chosen player is Damsel, they become a not-in-play townsfolk"));
                nightOrder.Add(("Damsel", "The minions seperately learn that the Damsel is in play"));
                nightOrder.Add(("Amnesiac", "If Amnesiac's ability wakes them on the 1st night, they do so"));
                nightOrder.Add(("Washerwoman", "Washerwoman learns a townsfolk and 2 players, one of these players is that townsfolk"));
                nightOrder.Add(("Librarian", "Librarian learns an outsider and 2 players, one of these players is that outsider. If there are no outsiders, Librarian learns this"));
                nightOrder.Add(("Investigator", "Investigator learns a minion and 2 players, one of these players is that minion"));
                nightOrder.Add(("Chef", "Chef learns how many pairs of evil players there are"));
                nightOrder.Add(("Empath", "Empath learns how many of their alive neighbours are evil"));
                nightOrder.Add(("Fortune Teller", "Fortune Teller chooses 2 players and learns if one of them registers as the demon"));
                nightOrder.Add(("Butler", "Butler chooses a player, they can only vote tomorrow if the chosen player votes"));
                nightOrder.Add(("Grandmother", "Grandmother learns a good player and their character"));
                nightOrder.Add(("Clockmaker", "Clockmaker learns how many steps the demon is from their nearest minion"));
                nightOrder.Add(("Dreamer", "Dreamer chooses a player and learns 1 good and 1 evil character, one of which is the chosen player's character"));
                nightOrder.Add(("Seamstress", "Once per game, Seamstress chooses 2 other players. Seamstress learns if the chosen players are of the same alignment"));
                nightOrder.Add(("Steward", "Steward learns a good player"));
                nightOrder.Add(("Knight", "Knight learns 2 players that are not the demon"));
                nightOrder.Add(("Noble", "Noble learns 3 players, only 1 of which is evil"));
                nightOrder.Add(("Balloonist", "Balloonist learns a player"));
                nightOrder.Add(("Shugenja", "Shugenja learns if the nearest evil player is clockwise or anti-clockwise. If the 2 closest evil players are equidistant from Shugenja, this information is arbitrary"));
                nightOrder.Add(("Village Idiot", "Village Idiot chooses a player and learns their alignment"));
                nightOrder.Add(("Bounty Hunter", "Bounty Hunter learns an evil player"));
                nightOrder.Add(("Nightwatchman", "Once per game, Nightwatchman chooses a player. The chosen player learns who Nightwatchman is"));
                nightOrder.Add(("Cult Leader", "Cult Leader becomes the alignment of one of their neighbours, they do not learn which alignment"));
                nightOrder.Add(("Spy", "Spy sees the grimoire"));
                nightOrder.Add(("Ogre", "Ogre chooses a player, they become the chosen player's alignment but do not find out what the alignment is"));
                nightOrder.Add(("High Priestess", "High Priestess learns which player the storyteller believes they should talk to"));
                nightOrder.Add(("General", "General learns which alignment the storyteller currently believes is winning"));
                nightOrder.Add(("Chambermaid", "Chambermaid chooses 2 alive players and learns how many of them woke tonight due to their ability"));
                nightOrder.Add(("Mathematician", "Mathematician learns how many character abilities worked abnormally due to another character's ability today"));
                nightOrder.Add(("Leviathan", "At dawn, announce publicly that the Leviathan is in play"));
                nightOrder.Add(("Vizier", "At dawn, it is publicly announced that a Vizier is in play and which player it is"));
            }
            else
            {
                nightOrder.Add(("Philosopher", "Once per game, Philosopher chooses a character and gains its ability. If the chosen character is in play, it becomes drunk"));
                nightOrder.Add(("Poppy Grower", "If Poppy Grower died today, the demon learns who the minions are and the minions learn who the demon is"));
                nightOrder.Add(("Sailor", "Sailor chooses a player. Either Sailor or the chosen player are drunk until the next night"));
                nightOrder.Add(("Engineer", "Once per game, chooses a demon to change the demon to, and chooses minions for the minions to become"));
                nightOrder.Add(("Preacher", "Preacher chooses a player. If the chosen player is a minion, their ability stops working and they learn this"));
                nightOrder.Add(("Xaan", "On the night equalling the number of outsiders of the 1st night, all townsfolk are poisoned for the day\", desc: \"On night X, all Townsfolk are poisoned until dusk\\r[X Outsiders]"));
                nightOrder.Add(("Poisoner", "Poisoner chooses a player to be poisoned today"));
                nightOrder.Add(("Courtier", "Once per game, Courtier chooses a character, this character is drunk for the next 3 days"));
                nightOrder.Add(("Innkeeper", "Innkeeper chooses 2 players, neither can die at night, and one is drunk until tomorrow night"));
                nightOrder.Add(("Wizard", "Once per game, Wizard may make a wish"));
                nightOrder.Add(("Gambler", "Gambler chooses a player and guesses their character, if they are incorrect they die"));
                nightOrder.Add(("Acrobat", "Acrobat chooses a player, if their choice is drunk or poisoned, Acrobat dies"));
                nightOrder.Add(("Snake Charmer", "Snake Charmer chooses an alive player. If the chosen player is the demon, the demon and Snake Charmer swap characters and alignments, then the new Snake Charmer is poisoned"));
                nightOrder.Add(("Monk", "Monk chooses another player, the chosen player cannot be killed by the demon tonight"));
                nightOrder.Add(("Organ Grinder", "Organ Grinder chooses whether or not to be drunk the following day"));
                nightOrder.Add(("Devil's Advocate", "Devil's Advocate chooses a living player different from the last choice to protect from execution tomorrow"));
                nightOrder.Add(("Witch", "Unless only 3 players remain, Witch chooses a player, if the chosen player nominates the following day, they die"));
                nightOrder.Add(("Cerenovus", "Cerenovus chooses a player to be \"mad\" that they are another character tomorrow"));
                nightOrder.Add(("Pit-Hag", "Pit-Hag chooses a player to become a character"));
                nightOrder.Add(("Fearmonger", "Fearmonger chooses a player, if they nominate and execute them, the chosen player's team loses. If the new choice is different from the last choice, it is publicly announce that the choice has changed at dawn"));
                nightOrder.Add(("Harpy", "Harpy chooses a player to be \"mad\" that another player is evil"));
                nightOrder.Add(("Mezepheles", "Once per game, if a good player spoke the Mezepheles phrase today, they become evil"));
                nightOrder.Add(("Summoner", "On the 3rd night, Summoner chooses a player to become a demon of their choice"));
                nightOrder.Add(("Lunatic", "If Lunatic chooses to kill player(s) at night, the real demon learns this choice"));
                nightOrder.Add(("Exorcist", "Exorcist chooses a different player from the last choice. If the demon is chosen, the demon learns who Exorcist is and does not wake to kill tonight"));
                nightOrder.Add(("Lycanthrope", "Lycanthrope chooses a player to kill. Unless the chosen player registers as evil, they die and the demon does not kill tonight"));
                nightOrder.Add(("Legion", "The storyteller chooses a player to kill"));
                nightOrder.Add(("Imp", "Imp chooses a player to kill"));
                nightOrder.Add(("Zombuul", "If nobody else died today, Zombuul chooses a player to kill"));
                nightOrder.Add(("Pukka", "Pukka chooses a player to poison, their choice dies a day later"));
                nightOrder.Add(("Shabaloth", "Shabaloth chooses 2 players to kill. A player they chose the night before might come back to life"));
                nightOrder.Add(("Po", "Po chooses a player to kill. If they choose nobody, the Po chooses 3 players to kill the next night"));
                nightOrder.Add(("Fang Gu", "Fang Gu chooses a player to kill"));
                nightOrder.Add(("No Dashii", "No Dashii chooses a player to kill"));
                nightOrder.Add(("Vortox", "Vortox chooses a player to kill"));
                nightOrder.Add(("Lord of Typhon", "Lord of Typhon chooses a player to kill"));
                nightOrder.Add(("Vigormortis", "Vigormortis chooses a player to kill"));
                nightOrder.Add(("Ojo", "Ojo chooses a character to kill. If their choice is not in play, the storyteller chooses a player to kill"));
                nightOrder.Add(("Al-Hadikhia", "Al-Hadikhia chooses 3 players, each chosen player chooses whether they live or die. If all 3 choose to live, they all die"));
                nightOrder.Add(("Lleech", "Lleech chooses a player to kill"));
                nightOrder.Add(("Lil' Monsta", "Minions choose which minion holds Lil' Monsta, the storyteller might choose a player to kill"));
                nightOrder.Add(("Yaggababble", "The storyteller chooses to kill up to as many players as the amount of times the Yaggababble spoke their secret phrase in public the day before"));
                nightOrder.Add(("Kazali", "Kazali chooses a player to kill"));
                nightOrder.Add(("Assassin", "Once per game, Assassin chooses a player to kill. They die even if protected somehow"));
                nightOrder.Add(("Godfather", "If an outsider died today, Godfather chooses a player to kill"));
                nightOrder.Add(("Gossip", "If Gossip's statement today was true, a player dies"));
                nightOrder.Add(("Hatter", "If Hatter died today, the minions and the demon may choose new minions and demons to become"));
                nightOrder.Add(("Barber", "If Barber died today, the demon can choose 2 players to swap characters"));
                nightOrder.Add(("Sweetheart", "If Sweetheart died today, the storyteller chooses a player to become drunk for the rest of the game"));
                nightOrder.Add(("Sage", "If Sage died to the demon tonight, Sage learns that the demon is one of 2 players"));
                nightOrder.Add(("Banshee", "If Banshee was killed by the demon, it is publicly announced that a Banshee died but not who Banshee was"));
                nightOrder.Add(("Professor", "Once per game, Professor chooses a dead player. If the chosen player is a townsfolk, they become alive again"));
                nightOrder.Add(("Choirboy", "If the demon killed the king tonight, Choirboy learns who the demon is"));
                nightOrder.Add(("Huntsman", "Once per game, Huntsman chooses a player. If the chosen player is Damsel, they become a not-in-play townsfolk"));
                nightOrder.Add(("Damsel", "Minions, that do not already know, seperately learn that the Damsel is in play"));
                nightOrder.Add(("Amnesiac", "If Amnesiac's ability wakes them up tonight night, they do so"));
                nightOrder.Add(("Farmer", "If Farmer died at night, another alive good player becomes a new Farmer and learns this"));
                nightOrder.Add(("Tinker", "The storyteller may choose to kill Tinker"));
                nightOrder.Add(("Moonchild", "If Moonchild soberly and healthily chose a good player due to their ability today, the chosen player dies"));
                nightOrder.Add(("Grandmother", "If Grandmother's learned player is killed by the demon, Grandmother dies"));
                nightOrder.Add(("Ravenkeeper", "If Ravenkeeper died tonight they choose a player and learn the chosen player's character"));
                nightOrder.Add(("Empath", "Empath learns how many of their alive neighbours are evil"));
                nightOrder.Add(("Fortune Teller", "Fortune Teller chooses 2 players and learns if one of them was the demon"));
                nightOrder.Add(("Undertaker", "Undertaker learns the character of today's executed player"));
                nightOrder.Add(("Dreamer", "Dreamer chooses a player and learns 1 good and 1 evil character, one of which is the chosen player's character"));
                nightOrder.Add(("Flowergirl", "Flowergirl learns whether or not a demon voted today"));
                nightOrder.Add(("Town Crier", "Town Crier learns if a minion nominated today"));
                nightOrder.Add(("Oracle", "Oracle learns how many dead players are evil"));
                nightOrder.Add(("Seamstress", "Once per game, Seamstress chooses 2 other players and learns whether or not the chosen players are of the same alignment"));
                nightOrder.Add(("Juggler", "Juggler learns how many of the guesses they publicly made today were correct"));
                nightOrder.Add(("Balloonist", "Balloonist learns a player of a different character type to the last player learned"));
                nightOrder.Add(("Village Idiot", "Village Idiot chooses a player and learns their alignment"));
                nightOrder.Add(("King", "If the number of dead players exceeds living players, King learns an alive player's character"));
                nightOrder.Add(("Bounty Hunter", "If Bounty Hunter's last learned player dies, they learn a new evil player"));
                nightOrder.Add(("Nightwatchman", "Once per game, Nightwatchman chooses a player. The chosen player learns who Nightwatchman is"));
                nightOrder.Add(("Cult Leader", "Cult Leader becomes the alignment of one of their neighbours, they do not learn which alignment"));
                nightOrder.Add(("Butler", "Butler chooses a player, they can only vote tomorrow if the chosen player votes"));
                nightOrder.Add(("Spy", "Spy sees the grimoire"));
                nightOrder.Add(("High Priestess", "High Priestess learns which player the storyteller believes they should talk to"));
                nightOrder.Add(("General", "General learns which alignment the storyteller currently believes is winning"));
                nightOrder.Add(("Chambermaid", "Chambermaid chooses 2 alive players and learns how many of them woke tonight due to their ability"));
                nightOrder.Add(("Mathematician", "Mathematician learns how many character abilities worked abnormally due to another character's ability today"));
                nightOrder.Add(("Leviathan", "At dawn, if 2 good players are executed, evil wins. At the dawn of the 5th day, evil wins"));
            }
            return nightOrder;
        }
        public static int GetNightOrder(string tokenName, bool first)
        {
            int result = -1;
            List<(string, string)> nightOrder;
            if (first)
            {
                nightOrder = firstNightOrder;
            }
            else
            {
                nightOrder = otherNightOrder;
            }
            IEnumerable<(string, string)> order = nightOrder.Where((x) => x.Item1 == tokenName);
            if (order.Count() == 1)
            {
                result = nightOrder.IndexOf(order.Single());
            }
            return result;
        }
        public static Dictionary<string, Token> GenerateDemons()
        {
            List<Token> demons = [];
            demons.Add(new("alhadikhia", "Al-Hadikhia", desc: "Each night\\*, you may choose 3 players (all players learn who): each silently chooses to live or die, but if all live, all die", url: "1/18/Icon_alhadikhia"));
            demons.Add(new("fanggu", "Fang Gu", addingTypes: new(outsiders: new(1)), desc: "Each night\\*, choose a player: they die. The 1st Outsider this kills becomes an evil Fang Gu & you die instead\r[+1 Outsider]", url: "0/0e/Icon_fanggu"));
            demons.Add(new("imp", "Imp", desc: "Each night\\*, choose a player: they die. If you kill yourself this way, a Minion becomes the Imp", url: "5/5c/Icon_imp"));
            demons.Add(new("kazali", "Kazali", desc: "Each night\\*, choose a player: they die. You choose which players are which Minions\r[-? to +? Outsiders]", url: "3/3c/Icon_kazali"));
            demons.Add(new("legion", "Legion", removingCharacters: ["Engineer"], desc: "Each night\\*, a player might die. Executions fail if only evil voted. You register as a Minion too\r[Most players are Legion]", url: "c/cb/Icon_legion"));
            demons.Add(new("leviathan", "Leviathan", desc: "If more than 1 good player is executed, evil wins. All players know you are in play. After day 5, evil wins", url: "a/a7/Icon_leviathan"));
            demons.Add(new("lilmonsta", "Lil' Monsta", removingCharacters: ["Summoner"], desc: "Each night, Minions choose who babysits Lil' Monsta & \"is the Demon\". Each night\\*, a player might die\r[+1 Minion]", url: "c/c3/Icon_lilmonsta"));
            demons.Add(new("lleech", "Lleech", desc: "Each night\\*, choose a player: they die. You start by choosing a player: they are poisoned. You die if & only if they are dead", url: "7/70/Icon_lleech"));
            demons.Add(new("lordoftyphon", "Lord of Typhon", removingCharacters: ["Summoner"], addingTypes: new(minions: new(1)), neighbours: [CharacterType.Minion, CharacterType.Minion], desc: "Each night\\*, choose a player: they die. Evil characters are in a line. You are in the middle\r[+1 Minion. -? to +? Outsiders]", url: "c/cf/Icon_lordoftyphon"));
            demons.Add(new("nodashii", "No Dashii", desc: "Each night\\*, choose a player: they die. Your 2 Townsfolk neighbors are poisoned", url: "e/eb/Icon_nodashii"));
            demons.Add(new("ojo", "Ojo", desc: "Each night\\*, choose a character: they die. If they are not in play, the Storyteller chooses who dies", url: "6/6f/Icon_ojo"));
            demons.Add(new("po", "Po", desc: "Each night\\*, you may choose a player: they die. If your last choice was no-one, choose 3 players tonight", url: "b/b2/Icon_po"));
            demons.Add(new("pukka", "Pukka", desc: "Each night, choose a player: they are poisoned. The previously poisoned player dies then becomes healthy", url: "f/f4/Icon_pukka"));
            demons.Add(new("riot", "Riot", desc: "On day 3, Minions become Riot & nominees die but nominate an alive player immediately. This must happen", url: "2/2d/Icon_riot"));
            demons.Add(new("shabaloth", "Shabaloth", desc: "Each night\\*, choose 2 players: they die. A dead player you chose last night might be regurgitated", url: "1/1f/Icon_shabaloth"));
            demons.Add(new("vigormortis", "Vigormortis", addingTypes: new(outsiders: new(-1)), desc: "Each night\\*, choose a player: they die. Minions you kill keep their ability & poison 1 Townsfolk neighbor\r[-1 Outsider]", url: "1/1a/Icon_vigormortis"));
            demons.Add(new("vortox", "Vortox", desc: "Each night\\*, choose a player: they die. Townsfolk abilities yield false info. Each day, if no-one is executed, evil wins", url: "8/89/Icon_vortox"));
            demons.Add(new("yaggababble", "Yaggababble", desc: "You start knowing a secret phrase. For each time you said it publicly today, a player might die", url: "0/08/Icon_yaggababble"));
            demons.Add(new("zombuul", "Zombuul", desc: "Each night\\*, if no-one died today, choose a player: they die. The 1st time you die, you live but register as dead", url: "1/15/Icon_zombuul"));
            Dictionary<string, Token> newDict = [];
            foreach (Token demon in demons)
            {
                demon.characterType = CharacterType.Demon;
                newDict.Add(demon.id, demon);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateMinions()
        {
            List<Token> minions = [];
            minions.Add(new("assassin", "Assassin", desc: "Once per game, at night\\*, choose a player: they die, even if for some reason they could not", url: "4/49/Icon_assassin"));
            minions.Add(new("baron", "Baron", addingTypes: new(outsiders: new(2)), desc: "There are extra Outsiders in play\r[+2 Outsiders]", url: "6/6d/Icon_baron"));
            minions.Add(new("boffin", "Boffin", desc: "The Demon (even if drunk or poisoned) has a not-in-play good character's ability. You both know which", url: "e/e0/Icon_boffin"));
            minions.Add(new("boomdandy", "Boomdandy", desc: "If you are executed, all but 3 players die. After a 10 to 1 countdown, the player with the most players pointing at them, dies", url: "2/20/Icon_boomdandy"));
            minions.Add(new("cerenovus", "Cerenovus", desc: "Each night, choose a player & a good character: they are \"mad\" they are this character tomorrow, or might be executed", url: "4/45/Icon_cerenovus"));
            minions.Add(new("devilsadvocate", "Devil's Advocate", desc: "Each night, choose a living player (different to last night): if executed tomorrow, they don't die", url: "0/09/Icon_devilsadvocate"));
            minions.Add(new("eviltwin", "Evil Twin", desc: "You & an opposing player know each other. If the good player is executed, evil wins. Good can't win if you both live", url: "f/f4/Icon_eviltwin"));
            minions.Add(new("fearmonger", "Fearmonger", desc: "Each night, choose a player: if you nominate & execute them, their team loses. All players know if you choose a new player", url: "1/11/Icon_fearmonger"));
            minions.Add(new("goblin", "Goblin", desc: "If you publicly claim to be the Goblin when nominated & are executed that day, your team wins", url: "e/e2/Icon_goblin"));
            minions.Add(new("godfather", "Godfather", addingTypes: new(outsiders: new(-1, 1, true)), removingCharacters: ["Heretic"], desc: "You start knowing which Outsiders are in play. If 1 died today, choose a player tonight: they die\r[-1 or +1 Outsider]", url: "d/d0/Icon_godfather"));
            minions.Add(new("harpy", "Harpy", desc: "Each night, choose 2 players: tomorrow, the 1st player is mad that the 2nd is evil, or one or both might die", url: "d/d3/Icon_harpy"));
            minions.Add(new("marionette", "Marionette", neighbours: [CharacterType.Demon], desc: "You think you are a good character, but you are not. The Demon knows who you are. You neighbor the Demon", url: "c/cf/Icon_marionette"));
            minions.Add(new("mastermind", "Mastermind", desc: "If the Demon dies by execution (ending the game), play for 1 more day. If a player is then executed, their team loses", url: "d/d5/Icon_mastermind"));
            minions.Add(new("mezepheles", "Mezepheles", desc: "You start knowing a secret word. The 1st good player to say this word becomes evil that night", url: "f/f2/Icon_mezepheles"));
            minions.Add(new("organgrinder", "Organ Grinder", desc: "All players keep their eyes closed when voting and the vote tally is secret. Each night, choose if you are drunk until dusk", url: "6/61/Icon_organgrinder"));
            minions.Add(new("pithag", "Pit-Hag", desc: "Each night\\*, choose a player & a character they become (if not in play). If a Demon is made, deaths tonight are arbitrary", url: "6/6b/Icon_pithag"));
            minions.Add(new("poisoner", "Poisoner", desc: "Each night, choose a player: they are poisoned tonight and tomorrow day", url: "b/b1/Icon_poisoner"));
            minions.Add(new("psychopath", "Psychopath", desc: "Each day, before nominations, you may publicly choose a player: they die. If executed, you only die if you lose roshambo", url: "a/a3/Icon_psychopath"));
            minions.Add(new("scarletwoman", "Scarlet Woman", desc: "If there are 5 or more players alive & the Demon dies, you become the Demon", url: "1/13/Icon_scarletwoman"));
            minions.Add(new("spy", "Spy", removingCharacters: ["Heretic"], desc: "Each night, you see the Grimoire. You might register as good & as a Townsfolk or Outsider, even if dead", url: "5/54/Icon_spy"));
            minions.Add(new("summoner", "Summoner", removingCharacters: ["Lord of Typhon", "Lil' Monsta"], addingTypes: new(demons: new(-1)), desc: "You get 3 bluffs. On the 3rd night, choose a player: they become an evil Demon of your choice\r[No Demon]", url: "1/1a/Icon_summoner"));
            minions.Add(new("vizier", "Vizier", desc: "All players know you are the Vizier. You cannot die during the day. If good voted, you may choose to execute immediately", url: "a/a4/Icon_vizier"));
            minions.Add(new("widow", "Widow", removingCharacters: ["Heretic"], desc: "On your 1st night, look at the Grimoire & choose a player: they are poisoned. 1 good player knows a Widow is in play", url: "9/99/Icon_widow"));
            minions.Add(new("witch", "Witch", desc: "Each night, choose a player: if they nominate tomorrow, they die. If just 3 players live, you lose this ability", url: "7/7b/Icon_witch"));
            minions.Add(new("wizard", "Wizard", desc: "Once per game, choose to make a wish. If granted, it might have a price & leave a clue as to its nature", url: "b/b5/Icon_wizard"));
            minions.Add(new("wraith", "Wraith", desc: "You may choose to open your eyes at night. You wake when other evil players do", url: "8/8f/Icon_wraith"));
            minions.Add(new("xaan", "Xaan", desc: "On night X, all Townsfolk are poisoned until dusk\r[X Outsiders]", url: "0/0c/Icon_xaan"));
            Dictionary<string, Token> newDict = [];
            foreach (Token minion in minions)
            {
                minion.characterType = CharacterType.Minion;
                newDict.Add(minion.id, minion);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateOutsiders()
        {
            List<Token> outsiders = [];
            outsiders.Add(new("barber", "Barber", desc: "If you died today or tonight, the Demon may choose 2 players (not another Demon) to swap characters", url: "1/16/Icon_barber"));
            outsiders.Add(new("butler", "Butler", desc: "Each night, choose a player (not yourself): tomorrow, you may only vote if they are voting too", url: "1/19/Icon_butler"));
            outsiders.Add(new("damsel", "Damsel", desc: "All Minions know a Damsel is in play. If a Minion publicly guesses you (once), your team loses", url: "d/dc/Icon_damsel"));
            outsiders.Add(new("drunk", "Drunk", desc: "You do not know you are the Drunk. You think you are a Townsfolk character, but you are not", url: "4/4a/Icon_drunk"));
            outsiders.Add(new("golem", "Golem", desc: "You may only nominate once per game. When you do, if the nominee is not the Demon, they die", url: "2/2b/Icon_golem"));
            outsiders.Add(new("goon", "Goon", desc: "Each night, the 1st player to choose you with their ability is drunk until dusk. You become their alignment", url: "6/6f/Icon_goon"));
            outsiders.Add(new("hatter", "Hatter", desc: "If you died today or tonight, the Minion & Demon players may choose new Minion & Demon characters to be", url: "4/44/Icon_hatter"));
            outsiders.Add(new("heretic", "Heretic", removingCharacters: ["Godfather", "Spy", "Widow"], desc: "Whoever wins, loses & whoever loses, wins, even if you are dead", url: "4/4a/Icon_heretic"));
            outsiders.Add(new("hermit", "Hermit", addingTypes: new(outsiders: new(-1, 0)), desc: "You have all Outsider abilities\r[-0 or -1 Outsider]", url: "b/b4/Icon_hermit"));
            outsiders.Add(new("klutz", "Klutz", desc: "When you learn that you died, publicly choose 1 alive player: if they are evil, your team loses", url: "b/bc/Icon_klutz"));
            outsiders.Add(new("lunatic", "Lunatic", desc: "You think you are a Demon, but you are not. The Demon knows who you are & who you choose at night", url: "6/64/Icon_lunatic"));
            outsiders.Add(new("moonchild", "Moonchild", desc: "When you learn that you died, publicly choose 1 alive player. Tonight, if it was a good player, they die", url: "d/dc/Icon_moonchild"));
            outsiders.Add(new("mutant", "Mutant", desc: "If you are \"mad\" about being an Outsider, you might be executed", url: "2/2e/Icon_mutant"));
            outsiders.Add(new("ogre", "Ogre", desc: "On your 1st night, choose a player (not yourself): you become their alignment (you don't know which) even if drunk or poisoned", url: "2/25/Icon_ogre"));
            outsiders.Add(new("plaguedoctor", "Plague Doctor", desc: "When you die, the Storyteller gains a Minion ability", url: "e/e2/Icon_plaguedoctor"));
            outsiders.Add(new("politician", "Politician", desc: "If you were the player most responsible for your team losing, you change alignment & win, even if dead", url: "a/a3/Icon_politician"));
            outsiders.Add(new("puzzlemaster", "Puzzlemaster", desc: "1 player is drunk, even if you die. If you guess (once) who it is, learn the Demon player, but guess wrong & get false info", url: "7/7a/Icon_puzzlemaster"));
            outsiders.Add(new("recluse", "Recluse", desc: "You might register as evil & as a Minion or Demon, even if dead", url: "6/60/Icon_recluse"));
            outsiders.Add(new("saint", "Saint", desc: "If you die by execution, your team loses", url: "c/c9/Icon_saint"));
            outsiders.Add(new("snitch", "Snitch", desc: "Each Minion gets 3 bluffs", url: "c/c1/Icon_snitch"));
            outsiders.Add(new("sweetheart", "Sweetheart", desc: "When you die, 1 player is drunk from now on", url: "6/6a/Icon_sweetheart"));
            outsiders.Add(new("tinker", "Tinker", desc: "You might die at any time", url: "9/98/Icon_tinker"));
            outsiders.Add(new("zealot", "Zealot", desc: "If there are 5 or more players alive, you must vote for every nomination", url: "1/16/Icon_zealot"));
            Dictionary<string, Token> newDict = [];
            foreach (Token outsider in outsiders)
            {
                outsider.characterType = CharacterType.Outsider;
                newDict.Add(outsider.id, outsider);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateTownsfolks()
        {
            List<Token> townsfolks = [];
            townsfolks.Add(new("acrobat", "Acrobat", desc: "Each night\\*, choose a player: if they are or become drunk or poisoned tonight, you die", url: "b/b5/Icon_acrobat"));
            townsfolks.Add(new("alchemist", "Alchemist", desc: "You have a Minion ability. When using this, the Storyteller may prompt you to choose differently", url: "5/54/Icon_alchemist"));
            townsfolks.Add(new("alsaahir", "Alsaahir", desc: "Each day, if you publicly guess which players are Minion(s) and which are Demon(s), good wins", url: "8/8e/Icon_alsaahir"));
            townsfolks.Add(new("amnesiac", "Amnesiac", desc: "You do not know what your ability is. Each day, privately guess what it is: you learn how accurate you are", url: "2/26/Icon_amnesiac"));
            townsfolks.Add(new("artist", "Artist", desc: "Once per game, during the day, privately ask the Storyteller any yes/no question", url: "1/1a/Icon_artist"));
            townsfolks.Add(new("atheist", "Atheist", desc: "The Storyteller can break the game rules, and if executed, good wins, even if you are dead\r[No evil characters]", url: "4/43/Icon_atheist"));
            townsfolks.Add(new("balloonist", "Balloonist", addingTypes: new(outsiders: new(0, 1)), desc: "Each night, you learn a player of a different character type than last night\r[+0 or +1 Outsider]", url: "c/cb/Icon_balloonist"));
            townsfolks.Add(new("banshee", "Banshee", desc: "If the Demon kills you, all players learn this. From now on, you may nominate twice per day and vote twice per nomination", url: "6/63/Icon_banshee"));
            townsfolks.Add(new("bountyhunter", "Bounty Hunter", desc: "You start knowing 1 evil player. If the player you know dies, you learn another evil player tonight\r[1 Townsfolk is evil]", url: "5/5b/Icon_bountyhunter"));
            townsfolks.Add(new("cannibal", "Cannibal", desc: "You have the ability of the recently killed executee. If they are evil, you are poisoned until a good player dies by execution", url: "8/8e/Icon_cannibal"));
            townsfolks.Add(new("chambermaid", "Chambermaid", desc: "Each night, choose 2 alive players (not yourself): you learn how many woke tonight due to their ability", url: "8/87/Icon_chambermaid"));
            townsfolks.Add(new("chef", "Chef", desc: "You start knowing how many pairs of evil players there are", url: "d/d5/Icon_chef"));
            townsfolks.Add(new("choirboy", "Choirboy", addingCharacters: ["King"], desc: "If the Demon kills the King, you learn which player is the Demon\r[+the King]", url: "d/d9/Icon_choirboy"));
            townsfolks.Add(new("clockmaker", "Clockmaker", desc: "You start knowing how many steps from the Demon to its nearest Minion", url: "3/3d/Icon_clockmaker"));
            townsfolks.Add(new("courtier", "Courtier", desc: "Once per game, at night, choose a character: they are drunk for 3 nights & 3 days", url: "e/e0/Icon_courtier"));
            townsfolks.Add(new("cultleader", "Cult Leader", desc: "Each night, you become the alignment of an alive neighbor. If all good players choose to join your cult, your team wins", url: "6/6c/Icon_cultleader"));
            townsfolks.Add(new("dreamer", "Dreamer", desc: "Each night, choose a player (not yourself or Travellers): you learn 1 good & 1 evil character, 1 of which is correct", url: "f/f2/Icon_dreamer"));
            townsfolks.Add(new("empath", "Empath", desc: "Each night, you learn how many of your 2 alive neighbors are evil", url: "1/13/Icon_empath"));
            townsfolks.Add(new("engineer", "Engineer", removingCharacters: ["Legion"], desc: "Once per game, at night, choose which Minions or which Demon is in play", url: "b/b9/Icon_engineer"));
            townsfolks.Add(new("exorcist", "Exorcist", desc: "Each night\\*, choose a player (different to last night): the Demon, if chosen, learns who you are then doesn't wake tonight", url: "c/c2/Icon_exorcist"));
            townsfolks.Add(new("farmer", "Farmer", desc: "When you die at night, an alive good player becomes a Farmer", url: "f/fe/Icon_farmer"));
            townsfolks.Add(new("fisherman", "Fisherman", desc: "Once per game, during the day, visit the Storyteller for some advice to help your team win", url: "1/19/Icon_fisherman"));
            townsfolks.Add(new("flowergirl", "Flowergirl", desc: "Each night\\*, you learn if a Demon voted today", url: "a/ac/Icon_flowergirl"));
            townsfolks.Add(new("fool", "Fool", desc: "The 1st time you die, you don't", url: "d/d9/Icon_fool"));
            townsfolks.Add(new("fortuneteller", "Fortune Teller", desc: "Each night, choose 2 players: you learn if either is a Demon. There is a good player that registers as a Demon to you", url: "9/97/Icon_fortuneteller"));
            townsfolks.Add(new("gambler", "Gambler", desc: "Each night\\*, choose a player & guess their character: if you guess wrong, you die", url: "f/fd/Icon_gambler"));
            townsfolks.Add(new("general", "General", desc: "Each night, you learn which alignment the Storyteller believes is winning: good, evil, or neither", url: "9/99/Icon_general"));
            townsfolks.Add(new("gossip", "Gossip", desc: "Each day, you may make a public statement. Tonight, if it was true, a player dies", url: "c/c7/Icon_gossip"));
            townsfolks.Add(new("grandmother", "Grandmother", desc: "You start knowing a good player & their character. If the Demon kills them, you die too", url: "2/26/Icon_grandmother"));
            townsfolks.Add(new("highpriestess", "High Priestess", desc: "Each night, learn which player the Storyteller believes you should talk to most", url: "6/63/Icon_highpriestess"));
            townsfolks.Add(new("huntsman", "Huntsman", addingCharacters: ["Damsel"], desc: "Once per game, at night, choose a living player: the Damsel, if chosen, becomes a not-in-play Townsfolk\r[+Damsel]", url: "a/a1/Icon_huntsman"));
            townsfolks.Add(new("innkeeper", "Innkeeper", desc: "Each night\\*, choose 2 players: they can't die tonight, but 1 is drunk until dusk", url: "0/0c/Icon_innkeeper"));
            townsfolks.Add(new("investigator", "Investigator", desc: "You start knowing that 1 of 2 players is a particular Minion", url: "a/ad/Icon_investigator"));
            townsfolks.Add(new("juggler", "Juggler", desc: "On your 1st day, publicly guess up to 5 players' characters. That night, you learn how many you got correct", url: "4/42/Icon_juggler"));
            townsfolks.Add(new("king", "King", desc: "Each night, if the dead equal or outnumber the living, you learn 1 alive character. The Demon knows you are the King", url: "d/dc/Icon_king"));
            townsfolks.Add(new("knight", "Knight", desc: "You start knowing 2 players that are not the Demon", url: "8/8e/Icon_knight"));
            townsfolks.Add(new("librarian", "Librarian", desc: "You start knowing that 1 of 2 players is a particular Outsider (Or that zero are in play)", url: "e/e0/Icon_librarian"));
            townsfolks.Add(new("lycanthrope", "Lycanthrope", desc: "Each night\\*, choose an alive player. If good, they die & the Demon doesn’t kill tonight. One good player registers as evil", url: "9/92/Icon_lycanthrope"));
            townsfolks.Add(new("magician", "Magician", desc: "The Demon thinks you are a Minion. Minions think you are a Demon", url: "9/93/Icon_magician"));
            townsfolks.Add(new("mathematician", "Mathematician", desc: "Each night, you learn how many players' abilities worked abnormally (since dawn) due to another character's ability", url: "f/f1/Icon_mathematician"));
            townsfolks.Add(new("mayor", "Mayor", desc: "If only 3 players live & no execution occurs, your team wins. If you die at night, another player might die instead", url: "a/a1/Icon_mayor"));
            townsfolks.Add(new("minstrel", "Minstrel", desc: "When a Minion dies by execution, all other players (except Travellers) are drunk until dusk tomorrow", url: "2/24/Icon_minstrel"));
            townsfolks.Add(new("monk", "Monk", desc: "Each night\\*, choose a player (not yourself): they are safe from the Demon tonight", url: "7/7c/Icon_monk"));
            townsfolks.Add(new("nightwatchman", "Nightwatchman", desc: "Once per game, at night, choose a player: they learn you are the Nightwatchman", url: "f/f0/Icon_nightwatchman"));
            townsfolks.Add(new("noble", "Noble", desc: "You start knowing 3 players, 1 and only 1 of which is evil", url: "c/cc/Icon_noble"));
            townsfolks.Add(new("oracle", "Oracle", desc: "Each night\\*, you learn how many dead players are evil", url: "b/bb/Icon_oracle"));
            townsfolks.Add(new("pacifist", "Pacifist", desc: "Executed good players might not die", url: "5/5d/Icon_pacifist"));
            townsfolks.Add(new("philosopher", "Philosopher", desc: "Once per game, at night, choose a good character: gain that ability. If this character is in play, they are drunk", url: "5/5d/Icon_philosopher"));
            townsfolks.Add(new("pixie", "Pixie", desc: "You start knowing 1 in-play Townsfolk. If you were mad that you were this character, you gain their ability when they die", url: "d/d5/Icon_pixie"));
            townsfolks.Add(new("poppygrower", "Poppy Grower", desc: "Minions & Demons do not know each other. If you die, they learn who each other are that night", url: "9/91/Icon_poppygrower"));
            townsfolks.Add(new("preacher", "Preacher", desc: "Each night, choose a player: a Minion, if chosen, learns this. All chosen Minions have no ability", url: "8/82/Icon_preacher"));
            townsfolks.Add(new("princess", "Princess", desc: "On your 1st day, if you nominated & executed a player, the Demon doesn’t kill tonight", url: "3/36/Icon_princess"));
            townsfolks.Add(new("professor", "Professor", desc: "Once per game, at night\\*, choose a dead player: if they are a Townsfolk, they are resurrected", url: "6/65/Icon_professor"));
            townsfolks.Add(new("ravenkeeper", "Ravenkeeper", desc: "If you die at night, you are woken to choose a player: you learn their character", url: "e/ef/Icon_ravenkeeper"));
            townsfolks.Add(new("sage", "Sage", desc: "If the Demon kills you, you learn that it is 1 of 2 players", url: "a/a0/Icon_sage"));
            townsfolks.Add(new("sailor", "Sailor", desc: "Each night, choose an alive player: either you or they are drunk until dusk. You can't die", url: "1/16/Icon_sailor"));
            townsfolks.Add(new("savant", "Savant", desc: "Each day, you may visit the Storyteller to learn 2 things in private: 1 is true & 1 is false", url: "d/d5/Icon_savant"));
            townsfolks.Add(new("seamstress", "Seamstress", desc: "Once per game, at night, choose 2 players (not yourself): you learn if they are the same alignment", url: "5/53/Icon_seamstress"));
            townsfolks.Add(new("shugenja", "Shugenja", desc: "You start knowing if your closest evil player is clockwise or anti-clockwise. If equidistant, this info is arbitrary", url: "1/11/Icon_shugenja"));
            townsfolks.Add(new("slayer", "Slayer", desc: "Once per game, during the day, publicly choose a player: if they are the Demon, they die", url: "d/d3/Icon_slayer"));
            townsfolks.Add(new("snakecharmer", "Snake Charmer", desc: "Each night, choose an alive player: a chosen Demon swaps characters & alignments with you & is then poisoned", url: "0/08/Icon_snakecharmer"));
            townsfolks.Add(new("soldier", "Soldier", desc: "You are safe from the Demon", url: "c/c3/Icon_soldier"));
            townsfolks.Add(new("steward", "Steward", desc: "You start knowing 1 good player", url: "f/fe/Icon_steward"));
            townsfolks.Add(new("tealady", "Tea Lady", desc: "If both your alive neighbors are good, they can't die", url: "1/16/Icon_tealady"));
            townsfolks.Add(new("towncrier", "Town Crier", desc: "Each night\\*, you learn if a Minion nominated today", url: "e/ef/Icon_towncrier"));
            townsfolks.Add(new("undertaker", "Undertaker", desc: "Each night\\*, you learn which character died by execution today", url: "0/05/Icon_undertaker"));
            townsfolks.Add(new("villageidiot", "Village Idiot", desc: "Each night, choose a player: you learn their alignment\r[+0 to +2 Village Idiots. 1 of the extras is drunk]", url: "d/da/Icon_villageidiot"));
            townsfolks.Add(new("virgin", "Virgin", desc: "The 1st time you are nominated, if the nominator is a Townsfolk, they are executed immediately", url: "d/d3/Icon_virgin"));
            townsfolks.Add(new("washerwoman", "Washerwoman", desc: "You start knowing that 1 of 2 players is a particular Townsfolk", url: "8/85/Icon_washerwoman"));
            Dictionary<string, Token> newDict = [];
            foreach (Token townsfolk in townsfolks)
            {
                townsfolk.characterType = CharacterType.Townsfolk;
                newDict.Add(townsfolk.id, townsfolk);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateTravellers()
        {
            List<Token> travellers = [];
            travellers.Add();
            Dictionary<string, Token> newDict = [];
            foreach (Token traveller in travellers)
            {
                traveller.characterType = CharacterType.Traveller;
                newDict.Add(traveller.id, traveller);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateFableds()
        {
            List<Token> fableds = [];
            fableds.Add();
            Dictionary<string, Token> newDict = [];
            foreach (Token fabled in fableds)
            {
                fabled.characterType = CharacterType.Fabled;
                newDict.Add(fabled.id, fabled);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateLorics()
        {
            List<Token> lorics = [];
            lorics.Add();
            Dictionary<string, Token> newDict = [];
            foreach (Token loric in lorics)
            {
                loric.characterType = CharacterType.Loric;
                newDict.Add(loric.id, loric);
            }
            return newDict;
        }
        public static int[] BaseCharacterNumbers(int playerCount)
        {
            if (playerCount < 5 || playerCount > 15)
            {
                return null;
            }
            return [ 1, PrimaryMinionCount(playerCount), PrimaryOutsiderCount(playerCount), PrimaryTownsfolkCount(playerCount) ];
        }
        public static int PrimaryMinionCount(int playerCount)
        {
            int count = 1;
            if (playerCount >= 10)
            {
                if (playerCount >= 13)
                {
                    count++;
                }
                count++;
            }
            return count;
        }
        public static int PrimaryOutsiderCount(int playerCount)
        {
            int count = 0;
            if (playerCount == 6 || playerCount == 8 || playerCount == 11 || playerCount == 14)
            {
                count = 1;
            }
            else if (playerCount == 9 || playerCount == 12 || playerCount == 15)
            {
                count = 2;
            }
            return count;
        }
        public static int PrimaryTownsfolkCount(int playerCount)
        {
            int count = 3;
            if (playerCount >= 7)
            {
                if (playerCount >= 10)
                {
                    if (playerCount >= 13)
                    {
                        count += 2;
                    }
                    count += 2;
                }
                count += 2;
            }
            return count;
        }
        public bool ScriptExists(string checkingScript, out string exactScript)
        {
            exactScript = string.Empty;
            bool result = false;
            if (scripts == null)
            {
                return false;
            }
            foreach (string name in scripts.Keys)
            {
                result = checkingScript.AreSimilar(name);
                if (result)
                {
                    exactScript = name;
                    break;
                }
            }
            return result;
        }
        public bool TokenExists(string checkingToken, out string exactToken)
        {
            exactToken = string.Empty;
            bool result = false;
            if (allTokens == null)
            {
                return false;
            }
            foreach (string name in allTokens.Keys)
            {
                result = checkingToken.AreSimilar(name);
                if (result)
                {
                    exactToken = name;
                    break;
                }
            }
            if (!result)
            {
                foreach (CharacterType type in types)
                {
                    if (customTokens[type].Count == 0)
                    {
                        continue;
                    }
                    foreach (string name in customTokens[type].Keys)
                    {
                        result = checkingToken.AreSimilar(name);
                        if (result)
                        {
                            exactToken = name;
                            break;
                        }
                    }
                    if (result)
                    {
                        break;
                    }
                }
            }
            return result;
        }
    }
}