using System.Linq;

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
    public class ScriptJSON(string name, string author, string logo, bool hide, string background, string almanac, string[] bootlegger, string[] firstOrder, string[] otherOrder)
    {
        public string id = "_meta";
        public string name = name;
        public string author = author;
        public string logo = logo;
        public bool hideTitle = hide;
        public string background = background;
        public string almanac = almanac;
        public string[] bootlegger = bootlegger;
        public string[] firstOrder = firstOrder;
        public string[] otherOrder = otherOrder;
        public static ScriptJSON Create(string name, string author = null, string logo = null, bool hideTitle = false, string background = null, string almanac = null, string[] bootlegger = null, string[] firstOrder = null, string[] otherOrder = null)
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
            return new ScriptJSON(name.Truncate(50), author.Truncate(50), logo, hideTitle, background, almanac, bootlegger.NullIfEmpty().Truncate(10), firstOrder.NullIfEmpty().Truncate(30), otherOrder.NullIfEmpty().Truncate(30));
        }
    }
    public class ScriptToken(string id)
    {
        public string id = id;
        public static ScriptToken Create(string id)
        {
            return new ScriptToken(id.Truncate(20));
        }
    }
    public class CustomScriptToken(string id, string name, string team, string ability, string edition, string[] images, string flavour, int first, string firstDesc, int other, string otherDesc, string[] remindersLocal, string[] remindersGlobal, bool setup, Jinx[] jinxes, CharacterIntegration[] integration)
    {
        public string id = id;
        public string name = name;
        public string[] image = images;
        public string team = team;
        public string edition = edition;
        public string ability = ability;
        public string flavor = flavour;
        public int firstNight = first;
        public string firstNightReminder = firstDesc;
        public int otherNight = other;
        public string otherNightReminder = otherDesc;
        public string[] reminders = remindersLocal;
        public string[] remindersGlobal = remindersGlobal;
        public bool setup = setup;
        public Jinx[] jinxes = jinxes;
        public CharacterIntegration[] special = integration;
        public static CustomScriptToken Create(string id, string name, CharacterType team, string ability, string[] images = null, string edition = null, string flavour = null, int firstNight = 0, string firstNightRemind = null, int otherNight = 0, string otherNightRemind = null, string[] remindersLocal = null, string[] remindersGlobal = null, bool setup = false, Jinx[] jinxes = null, CharacterIntegration[] integrations = null)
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
                for (int i = 0; i < remindersLocal.Length; i++)
                {
                    remindersLocal[i].Truncate(30);
                }
            }
            remindersGlobal = remindersGlobal.NullIfEmpty();
            if (remindersGlobal is not null)
            {
                remindersGlobal = remindersGlobal.Truncate(20);
                for (int i = 0; i < remindersGlobal.Length; i++)
                {
                    remindersGlobal[i].Truncate(30);
                }
            }
            jinxes = jinxes.NullIfEmpty();
            integrations = integrations.NullIfEmpty();
            images = images.NullIfEmpty();
            if (images is not null)
            {
                UriCreationOptions options = new();
                for (int i = 0; i < images.Length; i++)
                {
                    Uri.TryCreate(images[i], options, out Uri newURI);
                    if (newURI is null)
                    {
                        images = null;
                        break;
                    }
                    images[i] = newURI.AbsoluteUri;
                }
            }
            return new CustomScriptToken(id, name, team.ToString().ToLower(), ability, edition, images, flavour, firstNight, firstNightRemind, otherNight, otherNightRemind, remindersLocal, remindersGlobal, setup, jinxes, integrations);
        }
    }
    public class Jinx(string id, string reason)
    {
        public string id = id;
        public string reason = reason;
        public static Jinx Create(string id, string reason)
        {
            return new Jinx(id.Truncate(50), reason.Truncate(500));
        }
    }
    public class CharacterIntegration(string name, string type, object value, string time, string global)
    {
        public string type = type;
        public string name = name;
        public object value = value;
        public string time = time;
        public string global = global;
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
        public Range2D(int minAndMax)
        {
            min = minAndMax;
            max = minAndMax;
            onlyMinMax = true;
        }
        public Range2D(int minimumValue = 0, int maximumValue = 0, bool minMax = false)
        {
            min = minimumValue;
            max = maximumValue;
            onlyMinMax = minMax;
        }
        public int min;
        public int max;
        public bool onlyMinMax;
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
    }
    public class Token
    {
        public readonly string characterName;
        public CharacterType characterType;
        public readonly TypeRanges typesToAdd;
        public readonly string[] characterToAdd;
        public readonly string[] forbiddenPair;
        public readonly bool specialRule;
        public readonly CharacterType[] neighbourGuarantees;
        public readonly string description;
        public readonly int firstOrder;
        public readonly int otherOrder;
        public readonly string imageURL;
        public Token(string name, TypeRanges addingTypes = null, string[] addingCharacters = null, string[] removingCharacters = null, bool rule = false, CharacterType[] neighbours = null, string desc = "", string url = "")
        {
            characterName = name;
            addingTypes ??= new();
            typesToAdd = addingTypes;
            characterToAdd = addingCharacters;
            forbiddenPair = removingCharacters;
            specialRule = rule;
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
    }
    public class CustomToken(string name, TypeRanges addingTypes = null, string[] addingCharacters = null, string[] removingCharacters = null, bool rule = false, CharacterType[] neighbours = null, string desc = "", string url = "") : Token(name, addingTypes, addingCharacters, removingCharacters, rule, neighbours, desc, url)
    {
        public List<string> images = [];
        public string gameEdition;
        public string flavourText;
        public int firstNight;
        public int otherNight;
        public List<string> remindersLocal = [];
        public List<string> remindersGlobal = [];
        public bool useInSetup;
        public List<Jinx> jinxes = [];
        public List<CharacterIntegration> specialAbilities = [];
        public void EditImage(int index, string newLink)
        {
            if (images.Count == 0)
            {
                return;
            }
            index = Math.Clamp(index, 0, images.Count - 1);
            if (!Uri.TryCreate(newLink, new UriCreationOptions(), out Uri newURI))
            {
                return;
            }
            images[index] = newURI.AbsoluteUri;
        }
        public void InsertImageAt(int index, string newLink)
        {
            index = Math.Clamp(index, 0, images.Count - 1);
            if (!Uri.TryCreate(newLink, new UriCreationOptions(), out Uri newURI))
            {
                return;
            }
            images.Insert(index, newURI.AbsoluteUri);
        }
        public void EditLocalReminder(int index, string newReminder)
        {
            if (remindersLocal.Count == 0)
            {
                return;
            }
            index = Math.Clamp(index, 0, remindersLocal.Count - 1);
            remindersLocal[index] = newReminder;
        }
        public void InsertLocalReminderAt(int index, string newReminder)
        {
            index = Math.Clamp(index, 0, remindersLocal.Count - 1);
            remindersLocal.Insert(index, newReminder);
        }
        public void EditGlobalReminder(int index, string newReminder)
        {
            if (remindersGlobal.Count == 0)
            {
                return;
            }
            index = Math.Clamp(index, 0, remindersGlobal.Count - 1);
            remindersGlobal[index] = newReminder;
        }
        public void InsertGlobalReminderAt(int index, string newReminder)
        {
            index = Math.Clamp(index, 0, remindersGlobal.Count - 1);
            remindersGlobal.Insert(index, newReminder);
        }
        public void NewJinx(string relatedCharacter, string reason)
        {
            jinxes.Add(Jinx.Create(BOTCCharacters.TokenToId(relatedCharacter), reason));
        }
        public void EditJinx(string id, string newID = null, string newReason = null)
        {
            Jinx target = jinxes.Where((x) => x.id == id).FirstOrDefault();
            if (target == null)
            {
                return;
            }
            if (newID != null)
            {
                target.id = newID.Truncate(50);
            }
            if (newReason != null)
            {
                target.reason = newReason.Truncate(500);
            }
        }
        public void EditJinx(int index, string newID = null, string newReason = null)
        {
            if (jinxes.Count == 0)
            {
                return;
            }
            index = Math.Clamp(index, 0, jinxes.Count - 1);
            Jinx target = jinxes[index];
            if (newID != null)
            {
                target.id = newID.Truncate(50);
            }
            if (newReason != null)
            {
                target.reason = newReason.Truncate(500);
            }
        }
        public void InsertJinxAt(int index, Jinx jinx)
        {
            index = Math.Clamp(index, 0, jinxes.Count - 1);
            jinxes.Insert(index, jinx);
        }
        public void InsertJinxAt(int index, string id, string reason)
        {
            index = Math.Clamp(index, 0, jinxes.Count - 1);
            jinxes.Insert(index, Jinx.Create(id, reason));
        }
        public void NewIntegration(SpecialAbilityName name, SpecialAbilityType type, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            specialAbilities.Add(CharacterIntegration.Create(name, type, value, time, global));
        }
        public void EditIntegration(int index, SpecialAbilityName newName, SpecialAbilityType newType, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            if (specialAbilities.Count == 0)
            {
                return;
            }
            index = Math.Clamp(index, 0, specialAbilities.Count - 1);
            specialAbilities[index] = CharacterIntegration.Create(newName, newType, value, time, global);
        }
        public void InsertIntegrationAt(int index, CharacterIntegration ability)
        {
            index = Math.Clamp(index, 0, specialAbilities.Count - 1);
            specialAbilities.Insert(index, ability);
        }
        public void InsertIntegrationAt(int index, SpecialAbilityName name, SpecialAbilityType type, object value = null, GameTime time = GameTime.none, GlobalAbility global = GlobalAbility.none)
        {
            index = Math.Clamp(index, 0, specialAbilities.Count - 1);
            specialAbilities.Insert(index, CharacterIntegration.Create(name, type, value, time, global));
        }
    }
    public class ScriptInfo
    {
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
        public Dictionary<string, Token> AllTokens
        {
            get
            {
                return new Dictionary<string, Token>().Merge([..tokens.Values]);
            }
        }
        public ScriptInfo(ServerInfo info, string[] tokens, CustomToken[] custom = null, string name = "New Script", string author = "Anonymous", bool hide = false)
        {
            this.info = info;
            this.name = name;
            this.author = author;
            hideTitle = hide;
            for (int i = 0; i < BOTCCharacters.types.Length; i++)
            {
                this.tokens[BOTCCharacters.types[i]] = this.tokens[BOTCCharacters.types[i]].Merge(BOTCCharacters.tokens[BOTCCharacters.types[i]].Where((x) => tokens.Contains(x.Key)).ToDictionary());
            }
            if (custom != null)
            {
                for (int i = 0; i < custom.Length; i++)
                {
                    CustomToken customToken = custom[i];
                    this.tokens[customToken.characterType].Add(customToken.characterName, customToken);
                }
            }
        }
        public void OverrideTokens(List<string> tokens)
        {
            for (int i = 0; i < BOTCCharacters.types.Length; i++)
            {
                this.tokens[BOTCCharacters.types[i]].Clear();
                for (int j = 0; j < tokens.Count; j++)
                {
                    if (j < 0)
                    {
                        continue;
                    }
                    BOTCCharacters.tokens[BOTCCharacters.types[i]].TryGetValue(tokens[j], out Token token);
                    if (info.botcGame.customTokens[BOTCCharacters.types[i]].TryGetValue(tokens[j], out CustomToken customToken))
                    {
                        token = customToken;
                    }
                    if (token != null)
                    {
                        this.tokens[BOTCCharacters.types[i]].Add(token.characterName, token);
                        tokens.RemoveAt(j);
                        j--;
                    }
                }
            }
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
            [CharacterType.Townsfolk] = GenerateTownsfolks()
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
        public void Initialize(ServerInfo newInfo = null)
        {
            if (newInfo != null)
            {
                info = newInfo;
            }
            if (scripts == null || (scripts != null && scripts.Count == 0))
            {
                info?.Log("Making default BOTC scripts");
                scripts.Add("Trouble Brewing", new ScriptInfo(info, ["Washerwoman", "Librarian", "Investigator", "Chef", "Empath", "Fortune Teller", "Undertaker", "Monk", "Ravenkeeper", "Virgin", "Slayer", "Soldier", "Mayor", "Butler", "Drunk", "Recluse", "Saint", "Poisoner", "Spy", "Scarlet Woman", "Baron", "Imp"]));
                scripts.Add("Sects & Violets", new ScriptInfo(info, ["Clockmaker", "Dreamer", "Snake Charmer", "Mathematician", "Flowergirl", "Town Crier", "Oracle", "Savant", "Seamstress", "Philosopher", "Artist", "Juggler", "Sage", "Mutant", "Sweetheart", "Barber", "Klutz", "Evil Twin", "Witch", "Cerenovus", "Pit-Hag", "Fang Gu", "Vigormortis", "No Dashii", "Vortox"]));
                scripts.Add("Bad Moon Rising", new ScriptInfo(info, ["Grandmother", "Sailor", "Chambermaid", "Exorcist", "Innkeeper", "Gambler", "Gossip", "Courtier", "Professor", "Minstrel", "Tea Lady", "Pacifist", "Fool", "Goon", "Lunatic", "Tinker", "Moonchild", "Godfather", "Devil's Advocate", "Assassin", "Mastermind", "Zombuul", "Pukka", "Shabaloth", "Po"]));
            }
        }
        public List<Token> RollTokens(string[] script, int playerCount, out bool monstaGame)
        {
            monstaGame = false;
            List<Token> scriptTokens = [];
            for (int i = 0; i < script.Length; i++)
            {
                string name = script[i];
                if (allTokens.TryGetValue(name, out Token token))
                {
                    scriptTokens.Add(token);
                }
                else
                {
                    _ = info.Log($"\"{name}\" was not a valid token, did you misspell it?");
                }
            }
            List<Token> tokens = ChooseCharacters(scriptTokens, playerCount);
            if (tokens == null)
            {
                return null;
            }
            monstaGame = !tokens.Where((x) => x.characterType == CharacterType.Demon).Any() && !tokens.Contains(allTokens["Summoner"]);
            tokens.Sort((x, y) => x.characterType.CompareTo(y.characterType));
            for (int i = 0; i < tokens.Count; i++)
            {
                ConsoleColor consoleColor;
                switch (tokens[i].characterType)
                {
                    case CharacterType.Demon:
                        {
                            consoleColor = ConsoleColor.DarkRed;
                            break;
                        }
                    case CharacterType.Minion:
                        {
                            consoleColor = ConsoleColor.Red;
                            break;
                        }
                    case CharacterType.Outsider:
                        {
                            consoleColor = ConsoleColor.DarkCyan;
                            break;
                        }
                    default:
                        {
                            consoleColor = ConsoleColor.Cyan;
                            break;
                        }
                }
                _ = info.Log($"Token {i + 1}: \"{tokens[i].characterName}\"", consoleColor);
            }
            return tokens;
        }
        public List<Token> ChooseCharacters(List<Token> scriptTokens, int playerCount)
        {
            int[] counts = BaseCharacterNumbers(playerCount);
            _ = info.Log($"Starting counts: \"{counts[0]}, {counts[1]}, {counts[2]}, {counts[3]}\"");
            List<Token> initialPicks = [];
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] <= 0)
                {
                    continue;
                }
                List<Token> tokensOfType = scriptTokens.Where((x) => x.characterType == (CharacterType)Enum.ToObject(typeof(CharacterType), (byte)i)).ToList();
                for (int j = 0; j < counts[i]; j++)
                {
                    int newIndex = Random.Shared.Next(0, tokensOfType.Count);
                    initialPicks.Add(tokensOfType[newIndex]);
                    tokensOfType.RemoveAt(newIndex);
                }
            }
            for (int i = 0; i < initialPicks.Count - 1; ++i)
            {
                int newIndex = Random.Shared.Next(i, initialPicks.Count);
                (initialPicks[newIndex], initialPicks[i]) = (initialPicks[i], initialPicks[newIndex]);
            }
            List<string> completedSpecialRules = [];
            Dictionary<Token, int[]> countChangers = [];
            bool countsCorrect = false;
            int iterations = 0;
            while (!countsCorrect)
            {
                iterations++;
                completedSpecialRules.RemoveAll((x) => !initialPicks.Contains(allTokens[x]));
                for (int i = 0; i < counts.Length; i++)
                {
                    CharacterType type = (CharacterType)Enum.ToObject(typeof(CharacterType), (byte)i);
                    List<Token> initialTokensOfType = initialPicks.Where((x) => x.characterType == type).ToList();
                    List<Token> tokensOfType = scriptTokens.Where((x) => x.characterType == type && !initialTokensOfType.Contains(x)).ToList();
                    int pickNumber = initialTokensOfType.Count;
                    initialTokensOfType.RemoveAll(countChangers.ContainsKey);
                    while (pickNumber != counts[i])
                    {
                        if (pickNumber < counts[i])
                        {
                            pickNumber++;
                            if (tokensOfType.Count == 0)
                            {
                                break;
                            }
                            int addIndex = Random.Shared.Next(0, tokensOfType.Count);
                            initialPicks.Add(tokensOfType[addIndex]);
                            tokensOfType.RemoveAt(addIndex);
                        }
                        else
                        {
                            int removeIndex = -1;
                            if (initialTokensOfType.Count == 0)
                            {
                                if (countChangers.Count == 0)
                                {
                                    break;
                                }
                                List<Token> countChanger = [..countChangers.Keys];
                                removeIndex = Random.Shared.Next(0, countChanger.Count);
                                Token token = countChanger[removeIndex];
                                initialPicks.Remove(token);
                                if (token.characterType == type)
                                {
                                    pickNumber--;
                                }
                                int[] additions = countChangers[token];
                                for (int j = 0; j < counts.Length; j++)
                                {
                                    counts[j] -= additions[j];
                                }
                                _ = info.Log($"Removing {token.characterName} changed counts by \"{-additions[0]}, {-additions[1]}, {-additions[2]}, {-additions[3]}\"");
                                countChangers.Remove(token);
                            }
                            else
                            {
                                removeIndex = Random.Shared.Next(0, initialTokensOfType.Count);
                                Token token = initialTokensOfType[removeIndex];
                                initialPicks.Remove(token);
                                if (token.characterType == type)
                                {
                                    pickNumber--;
                                }
                                initialTokensOfType.RemoveAt(removeIndex);
                                if (countChangers.Count == 0)
                                {
                                    continue;
                                }
                                if (countChangers.TryGetValue(token, out int[] additions))
                                {
                                    for (int j = 0; j < counts.Length; j++)
                                    {
                                        counts[j] -= additions[j];
                                    }
                                    _ = info.Log($"Removing {token.characterName} changed counts by \"{-additions[0]}, {-additions[1]}, {-additions[2]}, {-additions[3]}\"");
                                    countChangers.Remove(token);
                                }
                            }
                        }
                    }
                }
                for (int i = 0; i < initialPicks.Count; i++)
                {
                    Token token = initialPicks[i];
                    if (countChangers.ContainsKey(token))
                    {
                        continue;
                    }
                    int[] additions = CalculateAdditions(token, counts, out bool changed);
                    if (changed)
                    {
                        for (int j = 0; j < counts.Length; j++)
                        {
                            counts[j] += additions[j];
                        }
                        countChangers.Add(token, additions);
                        _ = info.Log($"{token.characterName} changed counts by \"{additions[0]}, {additions[1]}, {additions[2]}, {additions[3]}\"");
                    }
                }
                initialPicks = SpecialRulesAdjustments(scriptTokens, initialPicks, completedSpecialRules, out completedSpecialRules, out Dictionary<Token, int[]> specialAdditions);
                List<Token> countChangersList = [..countChangers.Keys];
                for (int i = 0; i < countChangersList.Count; i++)
                {
                    if (initialPicks.Contains(countChangersList[i]))
                    {
                        continue;
                    }
                    int[] additions = countChangers[countChangersList[i]];
                    for (int j = 0; j < additions.Length; j++)
                    {
                        counts[j] -= additions[j];
                    }
                    countChangers.Remove(countChangersList[i]);
                }
                List<Token> specialAddTokens = [.. specialAdditions.Keys];
                for (int i = 0; i < specialAddTokens.Count; i++)
                {
                    int[] additions = specialAdditions[specialAddTokens[i]];
                    for (int j = 0; j < additions.Length; j++)
                    {
                        counts[j] += additions[j];
                    }
                    if (!countChangers.TryAdd(specialAddTokens[i], additions))
                    {
                        for (int j = 0; j < additions.Length; j++)
                        {
                            countChangers[specialAddTokens[i]][j] += additions[j];
                        }
                    }
                    _ = info.Log($"{specialAddTokens[i].characterName} changed counts by \"{additions[0]}, {additions[1]}, {additions[2]}, {additions[3]}\"");
                }
                _ = info.Log($"Current counts: \"{counts[0]}, {counts[1]}, {counts[2]}, {counts[3]}\"");
                int countsCorrected = 0;
                for (int i = 0; i < counts.Length; i++)
                {
                    CharacterType type = (CharacterType)Enum.ToObject(typeof(CharacterType), (byte)i);
                    List<Token> initialTokensOfType = initialPicks.Where((x) => x.characterType == type).ToList();
                    if (counts[i] == initialTokensOfType.Count)
                    {
                        countsCorrected++;
                    }
                }
                countsCorrect = countsCorrected >= 4;
                if (iterations >= 10)
                {
                    return null;
                }
            }
            _ = info.Log($"Final counts: \"{counts[0]}, {counts[1]}, {counts[2]}, {counts[3]}\"");
            return initialPicks;
        }
        public static int[] CalculateAdditions(Token token, int[] originalCounts, out bool changedCount)
        {
            changedCount = false;
            int[] additions = new int[4];
            Range2D[] ranges = token.typesToAdd.tokensToAdd;
            for (int i = 0; i < ranges.Length; i++)
            {
                Range2D range = ranges[i];
                int countChange = 0;
                if (range.onlyMinMax)
                {
                    int minOrMax = Random.Shared.Next(0, 2);
                    if (minOrMax == 0)
                    {
                        countChange = range.min;
                    }
                    else
                    {
                        countChange = range.max;
                    }
                }
                else
                {
                    countChange += Random.Shared.Next(range.min, range.max + 1);
                }
                int endValue = originalCounts[i] + additions[i] + countChange;
                if (endValue < 0)
                {
                    countChange -= endValue;
                }
                additions[i] += countChange;
                if (i != 3)
                {
                    additions[3] -= countChange;
                }
                if (countChange != 0)
                {
                    changedCount = true;
                }
            }
            return additions;
        }
        public List<Token> SpecialRulesAdjustments(List<Token> scriptTokens, List<Token> adjustedList, List<string> completedSpecialRules, out List<string> newCompleted, out Dictionary<Token, int[]> specialCounts)
        {
            specialCounts = [];
            List<(Token, Token)> finalAdditions = [];
            Dictionary<Token, Token> finalRemovals = [];
            bool blockEvil = false;
            for (int i = 0; i < adjustedList.Count; i++)
            {
                bool doingSpecialRule = false;
                Token token = adjustedList[i];
                if (completedSpecialRules.Contains(token.characterName))
                {
                    continue;
                }
                if (token.characterToAdd != null && token.characterToAdd.Length > 0)
                {
                    for (int j = 0; j < token.characterToAdd.Length; j++)
                    {
                        finalAdditions.Add((token, allTokens[token.characterToAdd[j]]));
                    }
                    completedSpecialRules.Add(token.characterName);
                }
                if (token.forbiddenPair != null && token.forbiddenPair.Length > 0)
                {
                    for (int j = 0; j < token.forbiddenPair.Length; j++)
                    {
                        Token pairToken = allTokens[token.forbiddenPair[j]];
                        if (!(finalRemovals.ContainsKey(pairToken) || finalRemovals.ContainsValue(pairToken)) && !(finalRemovals.ContainsKey(token) || finalRemovals.ContainsValue(token)))
                        {
                            if (Random.Shared.Next(0, 2) == 0)
                            {
                                finalRemovals.Add(token, pairToken);
                            }
                            else
                            {
                                finalRemovals.Add(pairToken, token);
                            }
                        }
                    }
                    completedSpecialRules.Add(token.characterName);
                }
                if (!token.specialRule || (blockEvil && (token.characterType == CharacterType.Demon || token.characterType == CharacterType.Minion)))
                {
                    continue;
                }
                List<string> tokenForbidden = [];
                if (token.forbiddenPair != null)
                {
                    tokenForbidden = [..token.forbiddenPair];
                }
                doingSpecialRule = true;
                switch (token.characterName)
                {
                    case "Atheist":
                        {
                            List<Token> script = scriptTokens;
                            int removed = adjustedList.RemoveAll((x) => x != token);
                            specialCounts.Add(token, [0, 0, 0, 1]);
                            _ = info.Log($"(Atheist) Removing Demons and Minions");
                            script.RemoveAll((x) => tokenForbidden.Contains(x.characterName) || x.characterType == CharacterType.Demon || x.characterType == CharacterType.Minion);
                            while (removed > 0)
                            {
                                if (script.Count == 0)
                                {
                                    break;
                                }
                                int index = Random.Shared.Next(0, script.Count);
                                specialCounts[token][(int)script[index].characterType] += 1;
                                adjustedList.Add(script[index]);
                                _ = info.Log($"(Atheist) Adding a {script[index].characterName}");
                                removed--;
                            }
                            blockEvil = true;
                            break;
                        }
                    case "Heretic":
                        {
                            if (adjustedList.Contains(allTokens["Baron"]))
                            {
                                List<Token> script = scriptTokens;
                                List<Token> availableTownsfolks = script.Where((x) => x.characterType == CharacterType.Townsfolk).ToList();
                                List<Token> outsiders = adjustedList.Where((x) => x.characterType == CharacterType.Outsider).ToList();
                                if (outsiders.Count > 0 && Random.Shared.Next(0, 2) == 0)
                                {
                                    int removeIndex = Random.Shared.Next(0, outsiders.Count);
                                    int addIndex = Random.Shared.Next(0, availableTownsfolks.Count);
                                    _ = info.Log($"(Heretic) Replacing a {outsiders[removeIndex].characterName} with a {availableTownsfolks[addIndex].characterName}!");
                                    specialCounts.Add(token, [0, 0, -1, 1]);
                                    adjustedList.Remove(outsiders[removeIndex]);
                                    adjustedList.Add(availableTownsfolks[addIndex]);
                                }
                            }
                            break;
                        }
                    case "Kazali":
                        {
                            List<Token> script = scriptTokens;
                            int removed = adjustedList.RemoveAll((x) => x.characterType == CharacterType.Minion);
                            specialCounts.Add(token, [0, -removed, 0, 0]);
                            _ = info.Log($"(Kazali) Removing Minions");
                            script.Remove(token);
                            script.RemoveAll((x) => tokenForbidden.Contains(x.characterName) || x.characterType != CharacterType.Townsfolk || adjustedList.Contains(x));
                            while (removed > 0)
                            {
                                if (script.Count == 0)
                                {
                                    break;
                                }
                                int index = Random.Shared.Next(0, script.Count);
                                specialCounts[token][(int)script[index].characterType] += 1;
                                adjustedList.Add(script[index]);
                                _ = info.Log($"(Kazali) Adding a {script[index].characterName}");
                                script.RemoveAt(index);
                                removed--;
                            }
                            List<Token> townsfolks = adjustedList;
                            townsfolks.Remove(token);
                            List<Token> availableOutsiders = script.Where((x) => x.characterType == CharacterType.Outsider && !adjustedList.Contains(x)).ToList();
                            int max = (int)MathF.Min(availableOutsiders.Count, townsfolks.Count);
                            int targetOutsiders = Random.Shared.Next(0, max);
                            targetOutsiders -= Random.Shared.Next(0, (int)MathF.Floor(max / 2));
                            for (int j = 0; j < targetOutsiders; j++)
                            {
                                int townsIndex = Random.Shared.Next(0, townsfolks.Count);
                                int outsIndex = Random.Shared.Next(0, availableOutsiders.Count);
                                adjustedList[adjustedList.IndexOf(townsfolks[townsIndex])] = availableOutsiders[outsIndex];
                                specialCounts[token][(int)CharacterType.Townsfolk] -= 1;
                                specialCounts[token][(int)CharacterType.Outsider] += 1;
                                _ = info.Log($"(Kazali) Replacing a {townsfolks[townsIndex].characterName} with a {availableOutsiders[outsIndex].characterName}");
                                townsfolks.RemoveAt(townsIndex);
                                availableOutsiders.RemoveAt(outsIndex);
                            }
                            break;
                        }
                    case "Legion":
                        {
                            List<Token> script = scriptTokens;
                            int removed = adjustedList.RemoveAll((x) => x.characterType == CharacterType.Minion || tokenForbidden.Contains(x.characterName));
                            specialCounts.Add(token, [0, -removed, 0, 0]);
                            _ = info.Log($"(Legion) Removing Minions");
                            script.Remove(token);
                            script.RemoveAll((x) => tokenForbidden.Contains(x.characterName) || x.characterType == CharacterType.Demon || x.characterType == CharacterType.Minion || adjustedList.Contains(x));
                            while (removed > 0)
                            {
                                if (script.Count == 0)
                                {
                                    break;
                                }
                                int index = Random.Shared.Next(0, script.Count);
                                specialCounts[token][(int)script[index].characterType] += 1;
                                adjustedList.Add(script[index]);
                                _ = info.Log($"(Legion) Adding a {script[index].characterName}");
                                script.RemoveAt(index);
                                removed--;
                            }
                            int legionCount = 0;
                            float halfPlayers = adjustedList.Count * (0.5f + (Random.Shared.NextSingle() / 6f));
                            while (legionCount < halfPlayers)
                            {
                                List<Token> toReplace = adjustedList.Where((x) => x.characterType != CharacterType.Demon).ToList();
                                int replacingIndex = Random.Shared.Next(0, toReplace.Count);
                                specialCounts[token][(int)toReplace[replacingIndex].characterType] -= 1;
                                specialCounts[token][(int)token.characterType] += 1;
                                adjustedList[adjustedList.IndexOf(toReplace[replacingIndex])] = token;
                                _ = info.Log($"(Legion) Replacing a {toReplace[replacingIndex].characterName} with a {token.characterName}");
                                legionCount++;
                            }
                            break;
                        }
                    case "Lil' Monsta":
                        {
                            List<Token> script = scriptTokens;
                            List<Token> availableMinions = script.Where((x) => !tokenForbidden.Contains(x.characterName) && x.characterType == CharacterType.Minion && !adjustedList.Contains(x)).ToList();
                            int minionIndex = Random.Shared.Next(0, availableMinions.Count);
                            specialCounts.Add(token, [-1, 0, 0, 0]);
                            specialCounts[token][(int)CharacterType.Minion] += 1;
                            adjustedList[adjustedList.IndexOf(token)] = availableMinions[minionIndex];
                            _ = info.Log($"(Lil' Monsta) Replacing a {token.characterName} with a {availableMinions[minionIndex].characterName}");
                            break;
                        }
                    case "Lord of Typhon":
                        {
                            List<Token> script = scriptTokens;
                            List<Token> townsfolks = adjustedList.Where((x) => x.characterType == CharacterType.Townsfolk).ToList();
                            List<Token> availableOutsiders = script.Where((x) => !tokenForbidden.Contains(x.characterName) && x.characterType == CharacterType.Outsider && !adjustedList.Contains(x)).ToList();
                            int max = Math.Min(availableOutsiders.Count, townsfolks.Count);
                            int targetOutsiders = Random.Shared.Next(0, max);
                            targetOutsiders -= Random.Shared.Next(0, (int)MathF.Floor(max / 2));
                            specialCounts.Add(token, [0, 0, 0, 0]);
                            for (int j = 0; j < targetOutsiders; j++)
                            {
                                int townsIndex = Random.Shared.Next(0, townsfolks.Count);
                                int outsIndex = Random.Shared.Next(0, availableOutsiders.Count);
                                specialCounts[token][(int)CharacterType.Townsfolk] -= 1;
                                specialCounts[token][(int)CharacterType.Outsider] += 1;
                                adjustedList[adjustedList.IndexOf(townsfolks[townsIndex])] = availableOutsiders[outsIndex];
                                _ = info.Log($"(Lord of Typhon) Replacing a {townsfolks[townsIndex].characterName} with a {availableOutsiders[outsIndex].characterName}");
                                townsfolks.RemoveAt(townsIndex);
                                availableOutsiders.RemoveAt(outsIndex);
                            }
                            break;
                        }
                    case "Village Idiot":
                        {
                            int numberToAdd = Random.Shared.Next(0, 3);
                            if (numberToAdd == 0)
                            {
                                break;
                            }
                            List<Token> townsfolks = adjustedList.Where((x) => x.characterType == CharacterType.Townsfolk && x != token).ToList();
                            for (int j = 0; j < numberToAdd; j++)
                            {
                                if (townsfolks.Count == 0)
                                {
                                    break;
                                }
                                int index = Random.Shared.Next(0, townsfolks.Count);
                                adjustedList[adjustedList.IndexOf(townsfolks[index])] = token;
                                _ = info.Log($"(Village Idiot) Replacing a {townsfolks[index].characterName} with a {token.characterName}");
                                townsfolks.RemoveAt(index);
                            }
                            break;
                        }
                    case "Xaan":
                        {
                            List<Token> script = scriptTokens;
                            List<Token> townsfolks = adjustedList.Where((x) => x.characterType == CharacterType.Townsfolk).ToList();
                            List<Token> availableOutsiders = script.Where((x) => !tokenForbidden.Contains(x.characterName) && x.characterType == CharacterType.Outsider && !adjustedList.Contains(x)).ToList();
                            int max = (int)MathF.Min(availableOutsiders.Count, townsfolks.Count);
                            int targetOutsiders = Random.Shared.Next(0, max);
                            targetOutsiders -= Random.Shared.Next(0, (int)MathF.Floor(max / 2));
                            specialCounts.Add(token, [0, 0, 0, 0]);
                            for (int j = 0; j < targetOutsiders; j++)
                            {
                                int townsIndex = Random.Shared.Next(0, townsfolks.Count);
                                int outsIndex = Random.Shared.Next(0, availableOutsiders.Count);
                                specialCounts[token][(int)CharacterType.Townsfolk] -= 1;
                                specialCounts[token][(int)CharacterType.Outsider] += 1;
                                adjustedList[adjustedList.IndexOf(townsfolks[townsIndex])] = availableOutsiders[outsIndex];
                                _ = info.Log($"(Xaan) Replacing a {townsfolks[townsIndex].characterName} with a {availableOutsiders[outsIndex].characterName}");
                                townsfolks.RemoveAt(townsIndex);
                                availableOutsiders.RemoveAt(outsIndex);
                            }
                            break;
                        }
                }
                if (doingSpecialRule)
                {
                    i = 0;
                    completedSpecialRules.Add(token.characterName);
                }
            }
            for (int i = 0; i < finalAdditions.Count; i++)
            {
                if (!adjustedList.Contains(finalAdditions[i].Item1) || adjustedList.Contains(finalAdditions[i].Item2))
                {
                    continue;
                }
                List<Token> toReplace = adjustedList.Where(finalRemovals.ContainsValue).ToList();
                toReplace.Remove(finalAdditions[i].Item1);
                if (toReplace.Count == 0)
                {
                    toReplace = adjustedList.Where((x) => x.characterType == finalAdditions[i].Item2.characterType).ToList();
                    toReplace.Remove(finalAdditions[i].Item1);
                    if (toReplace.Count == 0)
                    {
                        toReplace = adjustedList.Where((x) => x.characterType == CharacterType.Outsider).ToList();
                        toReplace.Remove(finalAdditions[i].Item1);
                        if (toReplace.Count == 0)
                        {
                            toReplace = adjustedList.Where((x) => x.characterType == CharacterType.Townsfolk).ToList();
                            toReplace.Remove(finalAdditions[i].Item1);
                            if (toReplace.Count == 0)
                            {
                                _ = info.Log($"No valid tokens were found to replace with {finalAdditions[i].Item2.characterName}!");
                                continue;
                            }
                        }
                    }
                }
                Token replacingToken = toReplace[Random.Shared.Next(0, toReplace.Count)];
                _ = info.Log($"(Final Additions) Replacing a {replacingToken.characterName} with a {finalAdditions[i].Item2.characterName}");
                specialCounts.TryAdd(finalAdditions[i].Item1, [0, 0, 0, 0]);
                specialCounts[finalAdditions[i].Item1][(int)replacingToken.characterType] -= 1;
                specialCounts[finalAdditions[i].Item1][(int)finalAdditions[i].Item2.characterType] += 1;
                adjustedList[adjustedList.IndexOf(replacingToken)] = finalAdditions[i].Item2;
            }
            foreach (KeyValuePair<Token, Token> pair in finalRemovals)
            {
                if (!adjustedList.Contains(pair.Key) || !adjustedList.Contains(pair.Value))
                {
                    continue;
                }
                Token removingToken = pair.Value;
                specialCounts.TryAdd(pair.Key, [0, 0, 0, 0]);
                specialCounts[pair.Key][(int)removingToken.characterType] -= 1;
                adjustedList.Remove(removingToken);
                List<Token> script = scriptTokens;
                List<string> keyForbiddenPairs = [..pair.Key.forbiddenPair];
                List<Token> availableTokens = script.Where((x) => x.characterType == removingToken.characterType && !keyForbiddenPairs.Contains(x.characterName)).ToList();
                if (availableTokens.Count == 0)
                {
                    _ = info.Log($"No available tokens to replace the {pair.Key.characterName} removed {removingToken.characterName} were found!");
                    continue;
                }
                int newIndex = Random.Shared.Next(0, availableTokens.Count);
                Token newToken = availableTokens[newIndex];
                _ = info.Log($"(Final Removals) Adding a {newToken.characterName} to replace a {removingToken.characterName}");
                specialCounts[pair.Key][(int)newToken.characterType] += 1;
                adjustedList.Add(newToken);
            }
            newCompleted = completedSpecialRules;
            return adjustedList;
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
            demons.Add(new("Al-Hadikhia", desc: "Each night\\*, you may choose 3 players (all players learn who): each silently chooses to live or die, but if all live, all die", url: "1/18/Icon_alhadikhia"));
            demons.Add(new("Fang Gu", addingTypes: new(outsiders: new(1)), desc: "Each night\\*, choose a player: they die. The 1st Outsider this kills becomes an evil Fang Gu & you die instead\r[+1 Outsider]", url: "0/0e/Icon_fanggu"));
            demons.Add(new("Imp", desc: "Each night\\*, choose a player: they die. If you kill yourself this way, a Minion becomes the Imp", url: "5/5c/Icon_imp"));
            demons.Add(new("Kazali", rule: true, desc: "Each night\\*, choose a player: they die. You choose which players are which Minions\r[-? to +? Outsiders]", url: "3/3c/Icon_kazali"));
            demons.Add(new("Legion", removingCharacters: ["Engineer"], rule: true, desc: "Each night\\*, a player might die. Executions fail if only evil voted. You register as a Minion too\r[Most players are Legion]", url: "c/cb/Icon_legion"));
            demons.Add(new("Leviathan", desc: "If more than 1 good player is executed, evil wins. All players know you are in play. After day 5, evil wins", url: "a/a7/Icon_leviathan"));
            demons.Add(new("Lil' Monsta", removingCharacters: ["Summoner"], rule: true, desc: "Each night, Minions choose who babysits Lil' Monsta & \"is the Demon\". Each night\\*, a player might die\r[+1 Minion]", url: "c/c3/Icon_lilmonsta"));
            demons.Add(new("Lleech", desc: "Each night\\*, choose a player: they die. You start by choosing a player: they are poisoned. You die if & only if they are dead", url: "7/70/Icon_lleech"));
            demons.Add(new("Lord of Typhon", removingCharacters: ["Summoner"], addingTypes: new(minions: new(1)), rule: true, neighbours: [CharacterType.Minion, CharacterType.Minion], desc: "Each night\\*, choose a player: they die. Evil characters are in a line. You are in the middle\r[+1 Minion. -? to +? Outsiders]", url: "c/cf/Icon_lordoftyphon"));
            demons.Add(new("No Dashii", desc: "Each night\\*, choose a player: they die. Your 2 Townsfolk neighbors are poisoned", url: "e/eb/Icon_nodashii"));
            demons.Add(new("Ojo", desc: "Each night\\*, choose a character: they die. If they are not in play, the Storyteller chooses who dies", url: "6/6f/Icon_ojo"));
            demons.Add(new("Po", desc: "Each night\\*, you may choose a player: they die. If your last choice was no-one, choose 3 players tonight", url: "b/b2/Icon_po"));
            demons.Add(new("Pukka", desc: "Each night, choose a player: they are poisoned. The previously poisoned player dies then becomes healthy", url: "f/f4/Icon_pukka"));
            demons.Add(new("Riot", desc: "On day 3, Minions become Riot & nominees die but nominate an alive player immediately. This must happen", url: "2/2d/Icon_riot"));
            demons.Add(new("Shabaloth", desc: "Each night\\*, choose 2 players: they die. A dead player you chose last night might be regurgitated", url: "1/1f/Icon_shabaloth"));
            demons.Add(new("Vigormortis", addingTypes: new(outsiders: new(-1)), desc: "Each night\\*, choose a player: they die. Minions you kill keep their ability & poison 1 Townsfolk neighbor\r[-1 Outsider]", url: "1/1a/Icon_vigormortis"));
            demons.Add(new("Vortox", desc: "Each night\\*, choose a player: they die. Townsfolk abilities yield false info. Each day, if no-one is executed, evil wins", url: "8/89/Icon_vortox"));
            demons.Add(new("Yaggababble", desc: "You start knowing a secret phrase. For each time you said it publicly today, a player might die", url: "0/08/Icon_yaggababble"));
            demons.Add(new("Zombuul", desc: "Each night\\*, if no-one died today, choose a player: they die. The 1st time you die, you live but register as dead", url: "1/15/Icon_zombuul"));
            Dictionary<string, Token> newDict = [];
            for (int i = 0; i < demons.Count; i++)
            {
                Token demon = demons[i];
                demon.characterType = CharacterType.Demon;
                newDict.Add(demon.characterName, demon);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateMinions()
        {
            List<Token> minions = [];
            minions.Add(new("Assassin", desc: "Once per game, at night\\*, choose a player: they die, even if for some reason they could not", url: "4/49/Icon_assassin"));
            minions.Add(new("Baron", addingTypes: new(outsiders: new(2)), desc: "There are extra Outsiders in play\r[+2 Outsiders]", url: "6/6d/Icon_baron"));
            minions.Add(new("Boffin", desc: "The Demon (even if drunk or poisoned) has a not-in-play good character's ability. You both know which", url: "e/e0/Icon_boffin"));
            minions.Add(new("Boomdandy", desc: "If you are executed, all but 3 players die. After a 10 to 1 countdown, the player with the most players pointing at them, dies", url: "2/20/Icon_boomdandy"));
            minions.Add(new("Cerenovus", desc: "Each night, choose a player & a good character: they are \"mad\" they are this character tomorrow, or might be executed", url: "4/45/Icon_cerenovus"));
            minions.Add(new("Devil's Advocate", desc: "Each night, choose a living player (different to last night): if executed tomorrow, they don't die", url: "0/09/Icon_devilsadvocate"));
            minions.Add(new("Evil Twin", desc: "You & an opposing player know each other. If the good player is executed, evil wins. Good can't win if you both live", url: "f/f4/Icon_eviltwin"));
            minions.Add(new("Fearmonger", desc: "Each night, choose a player: if you nominate & execute them, their team loses. All players know if you choose a new player", url: "1/11/Icon_fearmonger"));
            minions.Add(new("Goblin", desc: "If you publicly claim to be the Goblin when nominated & are executed that day, your team wins", url: "e/e2/Icon_goblin"));
            minions.Add(new("Godfather", addingTypes: new(outsiders: new(-1, 1, true)), removingCharacters: ["Heretic"], desc: "You start knowing which Outsiders are in play. If 1 died today, choose a player tonight: they die\r[-1 or +1 Outsider]", url: "d/d0/Icon_godfather"));
            minions.Add(new("Harpy", desc: "Each night, choose 2 players: tomorrow, the 1st player is mad that the 2nd is evil, or one or both might die", url: "d/d3/Icon_harpy"));
            minions.Add(new("Marionette", neighbours: [CharacterType.Demon], desc: "You think you are a good character, but you are not. The Demon knows who you are. You neighbor the Demon", url: "c/cf/Icon_marionette"));
            minions.Add(new("Mastermind", desc: "If the Demon dies by execution (ending the game), play for 1 more day. If a player is then executed, their team loses", url: "d/d5/Icon_mastermind"));
            minions.Add(new("Mezepheles", desc: "You start knowing a secret word. The 1st good player to say this word becomes evil that night", url: "f/f2/Icon_mezepheles"));
            minions.Add(new("Organ Grinder", desc: "All players keep their eyes closed when voting and the vote tally is secret. Each night, choose if you are drunk until dusk", url: "6/61/Icon_organgrinder"));
            minions.Add(new("Pit-Hag", desc: "Each night\\*, choose a player & a character they become (if not in play). If a Demon is made, deaths tonight are arbitrary", url: "6/6b/Icon_pithag"));
            minions.Add(new("Poisoner", desc: "Each night, choose a player: they are poisoned tonight and tomorrow day", url: "b/b1/Icon_poisoner"));
            minions.Add(new("Psychopath", desc: "Each day, before nominations, you may publicly choose a player: they die. If executed, you only die if you lose roshambo", url: "a/a3/Icon_psychopath"));
            minions.Add(new("Scarlet Woman", desc: "If there are 5 or more players alive & the Demon dies, you become the Demon", url: "1/13/Icon_scarletwoman"));
            minions.Add(new("Spy", removingCharacters: ["Heretic"], desc: "Each night, you see the Grimoire. You might register as good & as a Townsfolk or Outsider, even if dead", url: "5/54/Icon_spy"));
            minions.Add(new("Summoner", removingCharacters: ["Lord of Typhon", "Lil' Monsta"], addingTypes: new(demons: new(-1)), desc: "You get 3 bluffs. On the 3rd night, choose a player: they become an evil Demon of your choice\r[No Demon]", url: "1/1a/Icon_summoner"));
            minions.Add(new("Vizier", desc: "All players know you are the Vizier. You cannot die during the day. If good voted, you may choose to execute immediately", url: "a/a4/Icon_vizier"));
            minions.Add(new("Widow", removingCharacters: ["Heretic"], desc: "On your 1st night, look at the Grimoire & choose a player: they are poisoned. 1 good player knows a Widow is in play", url: "9/99/Icon_widow"));
            minions.Add(new("Witch", desc: "Each night, choose a player: if they nominate tomorrow, they die. If just 3 players live, you lose this ability", url: "7/7b/Icon_witch"));
            minions.Add(new("Wizard", desc: "Once per game, choose to make a wish. If granted, it might have a price & leave a clue as to its nature", url: "b/b5/Icon_wizard"));
            minions.Add(new("Wraith", desc: "You may choose to open your eyes at night. You wake when other evil players do", url: "8/8f/Icon_wraith"));
            minions.Add(new("Xaan", rule: true, desc: "On night X, all Townsfolk are poisoned until dusk\r[X Outsiders]", url: "0/0c/Icon_xaan"));
            Dictionary<string, Token> newDict = [];
            for (int i = 0; i < minions.Count; i++)
            {
                Token minion = minions[i];
                minion.characterType = CharacterType.Minion;
                newDict.Add(minion.characterName, minion);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateOutsiders()
        {
            List<Token> outsiders = [];
            outsiders.Add(new("Barber", desc: "If you died today or tonight, the Demon may choose 2 players (not another Demon) to swap characters", url: "1/16/Icon_barber"));
            outsiders.Add(new("Butler", desc: "Each night, choose a player (not yourself): tomorrow, you may only vote if they are voting too", url: "1/19/Icon_butler"));
            outsiders.Add(new("Damsel", desc: "All Minions know a Damsel is in play. If a Minion publicly guesses you (once), your team loses", url: "d/dc/Icon_damsel"));
            outsiders.Add(new("Drunk", desc: "You do not know you are the Drunk. You think you are a Townsfolk character, but you are not", url: "4/4a/Icon_drunk"));
            outsiders.Add(new("Golem", desc: "You may only nominate once per game. When you do, if the nominee is not the Demon, they die", url: "2/2b/Icon_golem"));
            outsiders.Add(new("Goon", desc: "Each night, the 1st player to choose you with their ability is drunk until dusk. You become their alignment", url: "6/6f/Icon_goon"));
            outsiders.Add(new("Hatter", desc: "If you died today or tonight, the Minion & Demon players may choose new Minion & Demon characters to be", url: "4/44/Icon_hatter"));
            outsiders.Add(new("Heretic", removingCharacters: ["Godfather", "Spy", "Widow"], rule: true, desc: "Whoever wins, loses & whoever loses, wins, even if you are dead", url: "4/4a/Icon_heretic"));
            outsiders.Add(new("Hermit", addingTypes: new(outsiders: new(-1, 0)), desc: "You have all Outsider abilities\r[-0 or -1 Outsider]", url: "b/b4/Icon_hermit"));
            outsiders.Add(new("Klutz", desc: "When you learn that you died, publicly choose 1 alive player: if they are evil, your team loses", url: "b/bc/Icon_klutz"));
            outsiders.Add(new("Lunatic", desc: "You think you are a Demon, but you are not. The Demon knows who you are & who you choose at night", url: "6/64/Icon_lunatic"));
            outsiders.Add(new("Moonchild", desc: "When you learn that you died, publicly choose 1 alive player. Tonight, if it was a good player, they die", url: "d/dc/Icon_moonchild"));
            outsiders.Add(new("Mutant", desc: "If you are \"mad\" about being an Outsider, you might be executed", url: "2/2e/Icon_mutant"));
            outsiders.Add(new("Ogre", desc: "On your 1st night, choose a player (not yourself): you become their alignment (you don't know which) even if drunk or poisoned", url: "2/25/Icon_ogre"));
            outsiders.Add(new("Plague Doctor", desc: "When you die, the Storyteller gains a Minion ability", url: "e/e2/Icon_plaguedoctor"));
            outsiders.Add(new("Politician", desc: "If you were the player most responsible for your team losing, you change alignment & win, even if dead", url: "a/a3/Icon_politician"));
            outsiders.Add(new("Puzzlemaster", desc: "1 player is drunk, even if you die. If you guess (once) who it is, learn the Demon player, but guess wrong & get false info", url: "7/7a/Icon_puzzlemaster"));
            outsiders.Add(new("Recluse", desc: "You might register as evil & as a Minion or Demon, even if dead", url: "6/60/Icon_recluse"));
            outsiders.Add(new("Saint", desc: "If you die by execution, your team loses", url: "c/c9/Icon_saint"));
            outsiders.Add(new("Snitch", desc: "Each Minion gets 3 bluffs", url: "c/c1/Icon_snitch"));
            outsiders.Add(new("Sweetheart", desc: "When you die, 1 player is drunk from now on", url: "6/6a/Icon_sweetheart"));
            outsiders.Add(new("Tinker", desc: "You might die at any time", url: "9/98/Icon_tinker"));
            outsiders.Add(new("Zealot", desc: "If there are 5 or more players alive, you must vote for every nomination", url: "1/16/Icon_zealot"));
            Dictionary<string, Token> newDict = [];
            for (int i = 0; i < outsiders.Count; i++)
            {
                Token outsider = outsiders[i];
                outsider.characterType = CharacterType.Outsider;
                newDict.Add(outsider.characterName, outsider);
            }
            return newDict;
        }
        public static Dictionary<string, Token> GenerateTownsfolks()
        {
            List<Token> townsfolks = [];
            townsfolks.Add(new("Acrobat", desc: "Each night\\*, choose a player: if they are or become drunk or poisoned tonight, you die", url: "b/b5/Icon_acrobat"));
            townsfolks.Add(new("Alchemist", desc: "You have a Minion ability. When using this, the Storyteller may prompt you to choose differently", url: "5/54/Icon_alchemist"));
            townsfolks.Add(new("Alsaahir", desc: "Each day, if you publicly guess which players are Minion(s) and which are Demon(s), good wins", url: "8/8e/Icon_alsaahir"));
            townsfolks.Add(new("Amnesiac", desc: "You do not know what your ability is. Each day, privately guess what it is: you learn how accurate you are", url: "2/26/Icon_amnesiac"));
            townsfolks.Add(new("Artist", desc: "Once per game, during the day, privately ask the Storyteller any yes/no question", url: "1/1a/Icon_artist"));
            townsfolks.Add(new("Atheist", rule: true, desc: "The Storyteller can break the game rules, and if executed, good wins, even if you are dead\r[No evil characters]", url: "4/43/Icon_atheist"));
            townsfolks.Add(new("Balloonist", addingTypes: new(outsiders: new(0, 1)), desc: "Each night, you learn a player of a different character type than last night\r[+0 or +1 Outsider]", url: "c/cb/Icon_balloonist"));
            townsfolks.Add(new("Banshee", desc: "If the Demon kills you, all players learn this. From now on, you may nominate twice per day and vote twice per nomination", url: "6/63/Icon_banshee"));
            townsfolks.Add(new("Bounty Hunter", desc: "You start knowing 1 evil player. If the player you know dies, you learn another evil player tonight\r[1 Townsfolk is evil]", url: "5/5b/Icon_bountyhunter"));
            townsfolks.Add(new("Cannibal", desc: "You have the ability of the recently killed executee. If they are evil, you are poisoned until a good player dies by execution", url: "8/8e/Icon_cannibal"));
            townsfolks.Add(new("Chambermaid", desc: "Each night, choose 2 alive players (not yourself): you learn how many woke tonight due to their ability", url: "8/87/Icon_chambermaid"));
            townsfolks.Add(new("Chef", desc: "You start knowing how many pairs of evil players there are", url: "d/d5/Icon_chef"));
            townsfolks.Add(new("Choirboy", addingCharacters: ["King"], desc: "If the Demon kills the King, you learn which player is the Demon\r[+the King]", url: "d/d9/Icon_choirboy"));
            townsfolks.Add(new("Clockmaker", desc: "You start knowing how many steps from the Demon to its nearest Minion", url: "3/3d/Icon_clockmaker"));
            townsfolks.Add(new("Courtier", desc: "Once per game, at night, choose a character: they are drunk for 3 nights & 3 days", url: "e/e0/Icon_courtier"));
            townsfolks.Add(new("Cult Leader", desc: "Each night, you become the alignment of an alive neighbor. If all good players choose to join your cult, your team wins", url: "6/6c/Icon_cultleader"));
            townsfolks.Add(new("Dreamer", desc: "Each night, choose a player (not yourself or Travellers): you learn 1 good & 1 evil character, 1 of which is correct", url: "f/f2/Icon_dreamer"));
            townsfolks.Add(new("Empath", desc: "Each night, you learn how many of your 2 alive neighbors are evil", url: "1/13/Icon_empath"));
            townsfolks.Add(new("Engineer", removingCharacters: ["Legion"], desc: "Once per game, at night, choose which Minions or which Demon is in play", url: "b/b9/Icon_engineer"));
            townsfolks.Add(new("Exorcist", desc: "Each night\\*, choose a player (different to last night): the Demon, if chosen, learns who you are then doesn't wake tonight", url: "c/c2/Icon_exorcist"));
            townsfolks.Add(new("Farmer", desc: "When you die at night, an alive good player becomes a Farmer", url: "f/fe/Icon_farmer"));
            townsfolks.Add(new("Fisherman", desc: "Once per game, during the day, visit the Storyteller for some advice to help your team win", url: "1/19/Icon_fisherman"));
            townsfolks.Add(new("Flowergirl", desc: "Each night\\*, you learn if a Demon voted today", url: "a/ac/Icon_flowergirl"));
            townsfolks.Add(new("Fool", desc: "The 1st time you die, you don't", url: "d/d9/Icon_fool"));
            townsfolks.Add(new("Fortune Teller", desc: "Each night, choose 2 players: you learn if either is a Demon. There is a good player that registers as a Demon to you", url: "9/97/Icon_fortuneteller"));
            townsfolks.Add(new("Gambler", desc: "Each night\\*, choose a player & guess their character: if you guess wrong, you die", url: "f/fd/Icon_gambler"));
            townsfolks.Add(new("General", desc: "Each night, you learn which alignment the Storyteller believes is winning: good, evil, or neither", url: "9/99/Icon_general"));
            townsfolks.Add(new("Gossip", desc: "Each day, you may make a public statement. Tonight, if it was true, a player dies", url: "c/c7/Icon_gossip"));
            townsfolks.Add(new("Grandmother", desc: "You start knowing a good player & their character. If the Demon kills them, you die too", url: "2/26/Icon_grandmother"));
            townsfolks.Add(new("High Priestess", desc: "Each night, learn which player the Storyteller believes you should talk to most", url: "6/63/Icon_highpriestess"));
            townsfolks.Add(new("Huntsman", addingCharacters: ["Damsel"], desc: "Once per game, at night, choose a living player: the Damsel, if chosen, becomes a not-in-play Townsfolk\r[+Damsel]", url: "a/a1/Icon_huntsman"));
            townsfolks.Add(new("Innkeeper", desc: "Each night\\*, choose 2 players: they can't die tonight, but 1 is drunk until dusk", url: "0/0c/Icon_innkeeper"));
            townsfolks.Add(new("Investigator", desc: "You start knowing that 1 of 2 players is a particular Minion", url: "a/ad/Icon_investigator"));
            townsfolks.Add(new("Juggler", desc: "On your 1st day, publicly guess up to 5 players' characters. That night, you learn how many you got correct", url: "4/42/Icon_juggler"));
            townsfolks.Add(new("King", desc: "Each night, if the dead equal or outnumber the living, you learn 1 alive character. The Demon knows you are the King", url: "d/dc/Icon_king"));
            townsfolks.Add(new("Knight", desc: "You start knowing 2 players that are not the Demon", url: "8/8e/Icon_knight"));
            townsfolks.Add(new("Librarian", desc: "You start knowing that 1 of 2 players is a particular Outsider (Or that zero are in play)", url: "e/e0/Icon_librarian"));
            townsfolks.Add(new("Lycanthrope", desc: "Each night\\*, choose an alive player. If good, they die & the Demon doesn’t kill tonight. One good player registers as evil", url: "9/92/Icon_lycanthrope"));
            townsfolks.Add(new("Magician", desc: "The Demon thinks you are a Minion. Minions think you are a Demon", url: "9/93/Icon_magician"));
            townsfolks.Add(new("Mathematician", desc: "Each night, you learn how many players' abilities worked abnormally (since dawn) due to another character's ability", url: "f/f1/Icon_mathematician"));
            townsfolks.Add(new("Mayor", desc: "If only 3 players live & no execution occurs, your team wins. If you die at night, another player might die instead", url: "a/a1/Icon_mayor"));
            townsfolks.Add(new("Minstrel", desc: "When a Minion dies by execution, all other players (except Travellers) are drunk until dusk tomorrow", url: "2/24/Icon_minstrel"));
            townsfolks.Add(new("Monk", desc: "Each night\\*, choose a player (not yourself): they are safe from the Demon tonight", url: "7/7c/Icon_monk"));
            townsfolks.Add(new("Nightwatchman", desc: "Once per game, at night, choose a player: they learn you are the Nightwatchman", url: "f/f0/Icon_nightwatchman"));
            townsfolks.Add(new("Noble", desc: "You start knowing 3 players, 1 and only 1 of which is evil", url: "c/cc/Icon_noble"));
            townsfolks.Add(new("Oracle", desc: "Each night\\*, you learn how many dead players are evil", url: "b/bb/Icon_oracle"));
            townsfolks.Add(new("Pacifist", desc: "Executed good players might not die", url: "5/5d/Icon_pacifist"));
            townsfolks.Add(new("Philosopher", desc: "Once per game, at night, choose a good character: gain that ability. If this character is in play, they are drunk", url: "5/5d/Icon_philosopher"));
            townsfolks.Add(new("Pixie", desc: "You start knowing 1 in-play Townsfolk. If you were mad that you were this character, you gain their ability when they die", url: "d/d5/Icon_pixie"));
            townsfolks.Add(new("Poppy Grower", desc: "Minions & Demons do not know each other. If you die, they learn who each other are that night", url: "9/91/Icon_poppygrower"));
            townsfolks.Add(new("Preacher", desc: "Each night, choose a player: a Minion, if chosen, learns this. All chosen Minions have no ability", url: "8/82/Icon_preacher"));
            townsfolks.Add(new("Princess", desc: "On your 1st day, if you nominated & executed a player, the Demon doesn’t kill tonight", url: "3/36/Icon_princess"));
            townsfolks.Add(new("Professor", desc: "Once per game, at night\\*, choose a dead player: if they are a Townsfolk, they are resurrected", url: "6/65/Icon_professor"));
            townsfolks.Add(new("Ravenkeeper", desc: "If you die at night, you are woken to choose a player: you learn their character", url: "e/ef/Icon_ravenkeeper"));
            townsfolks.Add(new("Sage", desc: "If the Demon kills you, you learn that it is 1 of 2 players", url: "a/a0/Icon_sage"));
            townsfolks.Add(new("Sailor", desc: "Each night, choose an alive player: either you or they are drunk until dusk. You can't die", url: "1/16/Icon_sailor"));
            townsfolks.Add(new("Savant", desc: "Each day, you may visit the Storyteller to learn 2 things in private: 1 is true & 1 is false", url: "d/d5/Icon_savant"));
            townsfolks.Add(new("Seamstress", desc: "Once per game, at night, choose 2 players (not yourself): you learn if they are the same alignment", url: "5/53/Icon_seamstress"));
            townsfolks.Add(new("Shugenja", desc: "You start knowing if your closest evil player is clockwise or anti-clockwise. If equidistant, this info is arbitrary", url: "1/11/Icon_shugenja"));
            townsfolks.Add(new("Slayer", desc: "Once per game, during the day, publicly choose a player: if they are the Demon, they die", url: "d/d3/Icon_slayer"));
            townsfolks.Add(new("Snake Charmer", desc: "Each night, choose an alive player: a chosen Demon swaps characters & alignments with you & is then poisoned", url: "0/08/Icon_snakecharmer"));
            townsfolks.Add(new("Soldier", desc: "You are safe from the Demon", url: "c/c3/Icon_soldier"));
            townsfolks.Add(new("Steward", desc: "You start knowing 1 good player", url: "f/fe/Icon_steward"));
            townsfolks.Add(new("Tea Lady", desc: "If both your alive neighbors are good, they can't die", url: "1/16/Icon_tealady"));
            townsfolks.Add(new("Town Crier", desc: "Each night\\*, you learn if a Minion nominated today", url: "e/ef/Icon_towncrier"));
            townsfolks.Add(new("Undertaker", desc: "Each night\\*, you learn which character died by execution today", url: "0/05/Icon_undertaker"));
            townsfolks.Add(new("Village Idiot", rule: true, desc: "Each night, choose a player: you learn their alignment\r[+0 to +2 Village Idiots. 1 of the extras is drunk]", url: "d/da/Icon_villageidiot"));
            townsfolks.Add(new("Virgin", desc: "The 1st time you are nominated, if the nominator is a Townsfolk, they are executed immediately", url: "d/d3/Icon_virgin"));
            townsfolks.Add(new("Washerwoman", desc: "You start knowing that 1 of 2 players is a particular Townsfolk", url: "8/85/Icon_washerwoman"));
            Dictionary<string, Token> newDict = [];
            for (int i = 0; i < townsfolks.Count; i++)
            {
                Token townsfolk = townsfolks[i];
                townsfolk.characterType = CharacterType.Townsfolk;
                newDict.Add(townsfolk.characterName, townsfolk);
            }
            return newDict;
        }
        public int[] BaseCharacterNumbers(int playerCount)
        {
            if (playerCount < 5 || playerCount > 15)
            {
                _ = info.Log("Player count is the wrong size to play BOTC!");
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
            List<string> scriptNames = [..scripts.Keys];
            for (int i = 0; i < scriptNames.Count; i++)
            {
                result = checkingScript.AreSimilar(scriptNames[i]);
                if (result)
                {
                    exactScript = scriptNames[i];
                    _ = info.Log($"Script: \"{exactScript}\" was found!");
                    break;
                }
            }
            if (!result)
            {
                _ = info.Log($"No script named \"{checkingScript}\" was found!");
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
            List<string> tokenNames = [..allTokens.Keys];
            for (int i = 0; i < tokenNames.Count; i++)
            {
                result = checkingToken.AreSimilar(tokenNames[i]);
                if (result)
                {
                    exactToken = tokenNames[i];
                    break;
                }
            }
            if (!result)
            {
                for (int i = 0; i < types.Length; i++)
                {
                    if (customTokens[types[i]].Count == 0)
                    {
                        continue;
                    }
                    tokenNames = [..customTokens[types[i]].Keys];
                    for (int j = 0; j < tokenNames.Count; j++)
                    {
                        result = checkingToken.AreSimilar(tokenNames[j]);
                        if (result)
                        {
                            exactToken = tokenNames[j];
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
        public static string TokenToId(string tokenName)
        {
            return tokenName.ToLower().Replace("-", "").Replace("'", "").Replace(" ", "");
        }
    }
}