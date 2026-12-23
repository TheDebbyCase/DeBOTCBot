using DeBOTCBot.Game;
using DeBOTCBot.Info;
using DeBOTCBot.Serialization;
using DeBOTCBot.Utilities;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
namespace DeBOTCBot.Builders;
//2 with pings for 11, at 10. either join to make it 11, so ping both

//when requesting ping, give maximum time to wait

//gather interest command, poll?

//script voting, poll?

//script builder....oh god....
internal class CharacterInfoBuilder(DiscordMessage message, Character character, Alignment alignment)
{
    internal CharacterInfoBuilder(DiscordMessage message, Character character) : this(message, character, character.Team.DefaultAlignment()) { }
    internal enum PageType
    {
        None,
        Jinxes,
        Integrations
    }
    internal readonly struct PageInfo(string character, Alignment alignment, bool advanced = false, PageType type = PageType.None, int page = 0)
    {
        internal string Character { get; } = character;
        internal Alignment Alignment { get; } = alignment;
        internal bool Advanced { get; } = advanced;
        internal PageType Type { get; } = type;
        internal int SubPage { get; } = page;
        internal PageInfo NewCharacterPage(Character newCharacter)
        {
            return newCharacter.Id == Character ? NewAlignmentPage(newCharacter.Team.DefaultAlignment()) : new(newCharacter.Id, newCharacter.Team.DefaultAlignment(), Advanced);
        }
        internal PageInfo NewAdvancedPage(bool newAdvanced)
        {
            return newAdvanced == Advanced ? this : new(Character, Alignment, newAdvanced);
        }
        internal PageInfo NewAlignmentPage(Alignment newAlignment)
        {
            return newAlignment == Alignment ? this : new(Character, newAlignment, Advanced, Type);
        }
        internal PageInfo NewTypePage(PageType newPageType)
        {
            return newPageType == Type ? this : new(Character, Alignment, Advanced, newPageType);
        }
        internal PageInfo NewSubPage(bool next)
        {
            return new(Character, Alignment, Advanced, Type, next ? SubPage + 1 : SubPage - 1);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(CharacterInfoBuilder builder)
        {
            return await CreateInfoMessage(builder.ServerId, builder.Ephemeral, builder.HasForward, builder.HasBack);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(ulong serverId, bool isEphemeral = false, bool hasForward = false, bool hasBack = false)
        {
            return await CreateInfoMessage(Type, await DataStorage.GetAnyCharacter(Character, serverId), Alignment, Advanced, isEphemeral, serverId, hasForward, hasBack, SubPage);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(PageType type, Character character, Alignment alignment, bool advanced, bool isEphemeral = false, ulong? serverId = null, bool hasForward = false, bool hasBack = false, int subPage = 0)
        {
            switch (type)
            {
                case PageType.Jinxes:
                {
                    return await CreateJinxInfoMessage(character, alignment, serverId.Value, hasForward, isEphemeral, subPage);
                }
                case PageType.Integrations:
                {
                    return await CreateIntegrationInfoMessage(character, alignment, hasForward, isEphemeral, subPage);
                }
                default:
                {
                    return await CreateCharacterInfoMessage(character, alignment, advanced, hasForward, hasBack, isEphemeral);
                }
            }
        }
        private static async Task<DiscordMessageBuilder> CreateIntegrationInfoMessage(Character character, Alignment alignment, bool hasForward, bool isEphemeral, int subPage)
        {
            DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("# ").Append(Formatter.Sanitize(character.Name)).AppendLine().Append("-# ").Append(character.Id);
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordThumbnailComponent(character.GetIconUrl(alignment).ToString())));
            components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent("## " + character.Team), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterViewAlignment", "Change Alignment", character.Team > Team.Traveller)));
            string editionString = await DataStorage.GetScriptName(character.Edition);
            if (string.IsNullOrWhiteSpace(editionString))
            {
                editionString = "Custom";
            }
            else if (editionString == character.Edition)
            {
                char[] array = editionString.ToCharArray();
                array[0] = char.ToUpper(array[0]);
                editionString = new(array);
            }
            components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent("### " + editionString), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterViewChange", "Change Character")));
            newString.Clear().AppendLine("## Integrations");
            CharacterIntegration[] specials = character.Special;
            int limit = 10;
            int startIndex = subPage * limit;
            int endAt = Math.Min(startIndex + limit, specials.Length);
            for (int i = startIndex; i < endAt; i++)
            {
                CharacterIntegration special = specials[i];
                newString.Append("### ").Append(special.Type).AppendLine(",\n*").Append(special.Name).Append('*');
                if (special.Time != null)
                {
                    newString.AppendLine().Append("At time \'").Append(special.Time.ToString().SpaceCaps()).Append('\'');
                }
                if (special.Value != null)
                {
                    newString.AppendLine().Append("Value of \'").Append(special.Value).Append('\'');
                }
                if (special.Global != null)
                {
                    newString.AppendLine().Append("Affects \'").Append(special.Global).Append("\' Globally");
                }
                components.Add(new DiscordTextDisplayComponent(newString.ToString()));
                newString.Clear();
                if (i == endAt - 1)
                {
                    continue;
                }
                components.Add(new DiscordSeparatorComponent(true));
            }
            List<DiscordButtonComponent> buttons = [new(DiscordButtonStyle.Secondary, "deBOTCCharacterViewBack", string.Empty, emoji: new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCCharacterViewForward", string.Empty, !hasForward, new("⏩"))];
            if (specials.Length > limit)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCCharacterViewPageBack", "Page " + subPage, subPage == 0));
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCCharacterViewPageNext", "Page " + (subPage + 2), endAt == specials.Length));
            }
            components.Add(new DiscordActionRowComponent(buttons));
            builder.AddContainerComponent(new(components, color: alignment.GetAlignmentColour(character.Team)));
            if (isEphemeral)
            {
                return builder;
            }
            return builder.AddActionRowComponent(new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCCharacterViewDelete", "Delete"));
        }
        private static async Task<DiscordMessageBuilder> CreateJinxInfoMessage(Character character, Alignment alignment, ulong serverId, bool hasForward, bool isEphemeral, int subPage)
        {
            DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("# ").Append(Formatter.Sanitize(character.Name)).AppendLine().Append("-# ").Append(character.Id);
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordThumbnailComponent(character.GetIconUrl(alignment).ToString())));
            components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent("## " + character.Team), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterViewAlignment", "Change Alignment", character.Team > Team.Traveller)));
            string editionString = await DataStorage.GetScriptName(character.Edition);
            if (string.IsNullOrWhiteSpace(editionString))
            {
                editionString = "Custom";
            }
            else if (editionString == character.Edition)
            {
                char[] array = editionString.ToCharArray();
                array[0] = char.ToUpper(array[0]);
                editionString = new(array);
            }
            components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent("### " + editionString), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterViewChange", "Change Character")));
            components.Add(new DiscordTextDisplayComponent(newString.Clear().AppendLine("## Jinxes").ToString()));
            Jinx[] jinxes = character.Jinxes;
            int limit = 5;
            int startIndex = subPage * limit;
            int endAt = Math.Min(startIndex + limit, jinxes.Length);
            for (int i = startIndex; i < endAt; i++)
            {
                Jinx jinx = jinxes[i];
                string jinxedId = jinx.Id;
                string jinxedName;
                if (BOTCData.CharacterIds.Contains(jinxedId))
                {
                    jinxedName = await DataStorage.GetCharacterName(jinxedId);
                }
                else
                {
                    jinxedName = await DataStorage.GetCustomCharacterName(serverId, jinxedId);
                    if (string.IsNullOrEmpty(jinxedName))
                    {
                        jinxedName = "Something went wrong!";
                    }
                }
                components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent(newString.Clear().Append("### ").AppendLine(Formatter.Sanitize(jinxedName)).Append('*').Append(Formatter.Sanitize(jinx.Reason).Replace(". ", ".\n").Replace("! ", "!\n").Replace("? ", "?\n")).Append('*').ToString()), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCCharacterViewCharacter" + jinxedId, "Character")));
                if (i == endAt - 1)
                {
                    continue;
                }
                components.Add(new DiscordSeparatorComponent(true));
            }
            List<DiscordButtonComponent> buttons = [new(DiscordButtonStyle.Secondary, "deBOTCCharacterViewBack", string.Empty, emoji: new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCCharacterViewForward", string.Empty, !hasForward, new("⏩"))];
            if (jinxes.Length > limit)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCCharacterViewPageBack", "Page " + subPage, subPage == 0));
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCCharacterViewPageNext", "Page " + (subPage + 2), endAt == jinxes.Length));
            }
            components.Add(new DiscordActionRowComponent(buttons));
            builder.AddContainerComponent(new(components, color: alignment.GetAlignmentColour(character.Team)));
            if (isEphemeral)
            {
                return builder;
            }
            return builder.AddActionRowComponent(new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCCharacterViewDelete", "Delete"));
        }
        private static async Task<DiscordMessageBuilder> CreateCharacterInfoMessage(Character character, Alignment alignment, bool advanced, bool hasForward, bool hasBack, bool isEphemeral)
        {
            DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("# ").Append(Formatter.Sanitize(character.Name));
            if (advanced)
            {
                newString.AppendLine().Append("-# ").Append(character.Id);
            }
            string editionString = await DataStorage.GetScriptName(character.Edition);
            if (string.IsNullOrWhiteSpace(editionString))
            {
                editionString = "Custom";
            }
            else if (editionString == character.Edition)
            {
                char[] array = editionString.ToCharArray();
                array[0] = char.ToUpper(array[0]);
                editionString = new(array);
            }
            if (!advanced)
            {
                newString.AppendLine().Append("## ").Append(character.Team).AppendLine().AppendLine().Append("### ").Append(editionString).AppendLine();
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordThumbnailComponent(character.GetIconUrl(alignment).ToString())));
            newString.Clear();
            if (advanced)
            {
                components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent("## " + character.Team), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterViewAlignment", "Change Alignment", character.Team > Team.Traveller)));
                components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent("### " + editionString), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterViewChange", "Change Character")));
            }
            newString.AppendLine().AppendLine(Formatter.Sanitize(character.Ability).Replace(". ", ".\n")).AppendLine().Append("-# ").Append(Formatter.Sanitize(character.Flavour).Replace(". ", ".\n-# ").Replace("! ", "!\n-# ").Replace("? ", "?\n-# ")).AppendLine();
            if (advanced)
            {
                int firstNight = character.FirstNight;
                int otherNight = character.OtherNight;
                if (firstNight >= 0)
                {
                    newString.AppendLine().Append("*First Night: ").Append(firstNight).Append("*\n").Append(Formatter.Sanitize(character.FirstNightReminder)).AppendLine();
                }
                if (otherNight >= 0)
                {
                    newString.AppendLine().Append("*Other Night: ").Append(otherNight).Append("*\n").Append(Formatter.Sanitize(character.OtherNightReminder)).AppendLine();
                }
                if (character.Reminders?.Length > 0)
                {
                    newString.AppendLine().Append("Reminder Token");
                    if (character.Reminders.Length > 1)
                    {
                        newString.Append('s');
                    }
                    newString.Append(": ").AppendJoin(", ", character.Reminders.Select(Formatter.Sanitize)).AppendLine();
                }
                if (character.GlobalReminders?.Length > 0)
                {
                    newString.AppendLine().Append("Global Reminder Token");
                    if (character.GlobalReminders.Length > 1)
                    {
                        newString.Append('s');
                    }
                    newString.Append(": ").AppendJoin(", ", character.GlobalReminders.Select(Formatter.Sanitize)).AppendLine();
                }
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCCharacterViewEdit", "Edit", !character.IsCustom)));
            List<DiscordButtonComponent> actionRow = [new(DiscordButtonStyle.Secondary, "deBOTCCharacterViewBack", string.Empty, !hasBack, new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCCharacterViewForward", string.Empty, !hasForward, new("⏩"))];
            string advancedToggle = "Advanced";
            if (advanced)
            {
                advancedToggle = "Basic";
                if (character.Jinxes?.Length > 0)
                {
                    actionRow.Add(new(DiscordButtonStyle.Success, "deBOTCCharacterViewJinxes", "Jinxes"));
                }
                if (character.Special?.Length > 0)
                {
                    actionRow.Add(new(DiscordButtonStyle.Success, "deBOTCCharacterViewSpecials", "Integrations"));
                }
            }
            actionRow.Add(new(DiscordButtonStyle.Danger, "deBOTCCharacterViewAdvanced", advancedToggle));
            components.Add(new DiscordActionRowComponent(actionRow));
            builder.AddContainerComponent(new(components, color: alignment.GetAlignmentColour(character.Team)));
            if (isEphemeral)
            {
                return builder;
            }
            return builder.AddActionRowComponent(new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCCharacterViewDelete", "Delete"));
        }
        public override readonly bool Equals(object obj)
        {
            return obj is PageInfo page && Character == page.Character && Alignment == page.Alignment && Type == page.Type && Advanced == page.Advanced && SubPage == page.SubPage;
        }
        public static bool operator == (PageInfo left, PageInfo right)
        {
            return left.Equals(right);
        }
        public static bool operator != (PageInfo left, PageInfo right)
        {
            return !left.Equals(right);
        }
        public override readonly int GetHashCode()
        {
            return Character.GetHashCode() + Alignment.GetHashCode() + Type.GetHashCode() + Advanced.GetHashCode() + SubPage.GetHashCode();
        }
    }
    internal ulong Id { get; } = message.Id;
    internal ulong ChannelId { get; } = message.ChannelId;
    internal ulong ServerId { get; } = message.Channel.GuildId.Value;
    internal bool Ephemeral { get; } = message.Flags.HasValue && message.Flags.Value.HasFlag(DiscordMessageFlags.Ephemeral);
    private List<PageInfo> BackPages { get; } = [new(character.Id, alignment)];
    private int PageIndex { get; set; } = 0;
    internal PageInfo Current => BackPages[PageIndex];
    private bool HasForward => PageIndex < BackPages.Count - 1;
    private bool HasBack => BackPages.Count > 0 && PageIndex > 0;
    internal static async Task<DiscordMessageBuilder> InitialMessage(Character character, bool isEphemeral)
    {
        return await InitialMessage(character, character.Team.DefaultAlignment(), isEphemeral);
    }
    internal static async Task<DiscordMessageBuilder> InitialMessage(Character character, Alignment alignment, bool isEphemeral)
    {
        return await PageInfo.CreateInfoMessage(PageType.None, character, alignment, false, isEphemeral);
    }
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        bool modal = false;
        ServerInfo info = DeBOTCBot.Servers[args.Guild.Id];
        CharacterInfoBuilder characterInfoBuilder = await info.GetCharacterInfoBuilder(args.Message.Id) ?? throw new KeyNotFoundException($"Could not find character info builder with ID \"{args.Message.Id}\"!");
        bool update = false;
        PageInfo page = characterInfoBuilder.Current;
        switch (id)
        {
            case "Alignment":
            {
                Alignment newAlignment = page.Alignment + 1;
                characterInfoBuilder.NewPage(page.NewAlignmentPage(!Enum.IsDefined(newAlignment) || newAlignment == Alignment.Either && (await DataStorage.GetAnyCharacter(page.Character, args.Guild.Id)).Team != Team.Traveller ? Alignment.Good : newAlignment));
                update = true;
                break;
            }
            case "Change":
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateChangeModal());
                modal = true;
                break;
            }
            case "Back":
            {
                characterInfoBuilder.PageIndex--;
                update = true;
                break;
            }
            case "Forward":
            {
                characterInfoBuilder.PageIndex++;
                update = true;
                break;
            }
            case "Jinxes":
            {
                characterInfoBuilder.NewPage(page.NewTypePage(PageType.Jinxes));
                update = true;
                break;
            }
            case "Specials":
            {
                characterInfoBuilder.NewPage(page.NewTypePage(PageType.Integrations));
                update = true;
                break;
            }
            case "Advanced":
            {
                characterInfoBuilder.NewPage(page.NewAdvancedPage(!page.Advanced));
                update = true;
                break;
            }
            case "Edit":
            {
                //send custom character creator message

                //await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterInfoBuilder.InitialMessage(character, true)).AsEphemeral());
                //DiscordMessage characterMessage = await args.Interaction.GetOriginalResponseAsync();
                //await info.AddCharacterInfoBuilder(characterMessage.Id, new(characterMessage, character), true);
                break;
            }
            case "Delete":
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
                if (args.Interaction.User is not DiscordMember member || !member.Permissions.HasPermission(DiscordPermission.ManageMessages))
                {
                    await args.Interaction.CreateFollowupMessageAsync(new DiscordFollowupMessageBuilder().AsEphemeral().WithContent("You do not have permission to delete this message!"));
                    break;
                }
                await args.Message.DeleteAsync();
                break;
            }
            case "PageNext":
            {
                characterInfoBuilder.NewPage(page.NewSubPage(true));
                update = true;
                break;
            }
            case "PageBack":
            {
                characterInfoBuilder.NewPage(page.NewSubPage(false));
                update = true;
                break;
            }
            default:
            {
                if (id.StartsWith("Character"))
                {
                    characterInfoBuilder.NewPage(page.NewCharacterPage(await DataStorage.GetAnyCharacter(id["Character".Length..], args.Guild.Id)));
                    update = true;
                    break;
                }
                throw new ArgumentException("Button ID was invalid!", id);
            }
        }
        if (!update)
        {
            return modal;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await characterInfoBuilder.GetUpdatedResponse());
        return false;
    }
    internal static async Task Modal(ModalSubmittedEventArgs args, string id)
    {
        ServerInfo info = DeBOTCBot.Servers[args.Interaction.GuildId.Value];
        if (!id.StartsWith("Change"))
        {
            throw new ArgumentException($"CharacterViewModal received with invalid ID \"{id}\"!");
        }
        CharacterInfoBuilder characterInfoBuilder = await info.GetCharacterInfoBuilder(args.Interaction.Message.Id) ?? throw new KeyNotFoundException($"Could not find character info builder with ID \"{args.Interaction.Message.Id}\"!");
        if (!args.Values.TryGetValue("deBOTCCharacterViewModalChangeCharacter", out TextInputModalSubmission modalCharacter))
        {
            throw new KeyNotFoundException($"Could not find modal value for ID \"deBOTCCharacterViewModalChangeCharacter\"!");
        }
        string characterNameOrId = modalCharacter.Value;
        Character newCharacter = await DataStorage.GetAnyCharacterFromName(characterNameOrId, info.GuildId);
        if (newCharacter == null)
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().AsEphemeral().WithContent($"Character with Name or ID \"{characterNameOrId}\" could not be found!"));
            return;
        }
        characterInfoBuilder.NewPage(characterInfoBuilder.Current.NewCharacterPage(newCharacter));
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, new DiscordInteractionResponseBuilder(await characterInfoBuilder.GetUpdatedMessage()).AsEphemeral(characterInfoBuilder.Ephemeral));
    }
    private static DiscordModalBuilder CreateChangeModal()
    {
        return new DiscordModalBuilder().WithTitle("View New Character").WithCustomId("deBOTCCharacterViewModalChange").AddTextInput(new("deBOTCCharacterViewModalChangeCharacter", "Enter new character here..."), "Character Name or ID:");
    }
    private void NewPage(PageInfo newPage)
    {
        int lastPage = PageIndex - 1;
        if (HasBack && BackPages[lastPage] == newPage)
        {
            PageIndex = lastPage;
            return;
        }
        bool notLast = HasForward;
        PageIndex++;
        if (notLast && BackPages[PageIndex] != newPage)
        {
            BackPages.RemoveRange(PageIndex, BackPages.Count - PageIndex);
        }
        BackPages.Add(newPage);
    }
    private async Task<DiscordInteractionResponseBuilder> GetUpdatedResponse()
    {
        return new DiscordInteractionResponseBuilder(await GetUpdatedMessage()).AsEphemeral(Ephemeral);
    }
    private async Task<DiscordMessageBuilder> GetUpdatedMessage()
    {
        return await Current.CreateInfoMessage(this);
    }
}
internal class ScriptInfoBuilder(DiscordMessage message, ScriptFull script)
{
    internal enum PageType
    {
        None,
        FirstOrder,
        OtherOrder,
        Bootlegger
    }
    internal readonly struct PageInfo(bool advanced = false, PageType type = PageType.None, int page = 0)
    {
        internal bool Advanced { get; } = advanced;
        internal PageType Type { get; } = type;
        internal int SubPage { get; } = page;
        internal PageInfo NewAdvancedPage(bool newAdvanced)
        {
            return newAdvanced == Advanced ? this : new(newAdvanced, Type);
        }
        internal PageInfo NewTypePage(PageType newPageType)
        {
            return newPageType == Type ? this : new(Advanced, newPageType);
        }
        internal PageInfo NewSubPage(bool next)
        {
            return new(Advanced, Type, next ? SubPage + 1 : SubPage - 1);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(ScriptInfoBuilder builder)
        {
            return await CreateInfoMessage(await DataStorage.GetAnyScript(builder.Script, builder.ServerId, builder.Author), builder.ServerId, builder.Ephemeral, builder.HasForward, builder.HasBack);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(ScriptFull script, ulong? serverId = null, bool isEphemeral = false, bool hasForward = false, bool hasBack = false)
        {
            return await CreateInfoMessage(Type, script, Advanced, serverId, isEphemeral, hasForward, hasBack, SubPage);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(PageType type, ScriptFull script, bool advanced, ulong? serverId = null, bool isEphemeral = false, bool hasForward = false, bool hasBack = false, int subPage = 0)
        {
            switch (type)
            {
                case PageType.FirstOrder:
                {
                    return await CreateOrderInfoMessage(script, true, advanced, serverId, hasForward, isEphemeral);
                }
                case PageType.OtherOrder:
                {
                    return await CreateOrderInfoMessage(script, false, advanced, serverId, hasForward, isEphemeral);
                }
                case PageType.Bootlegger:
                {
                    return CreateBootleggerInfoMessage(script, hasForward, isEphemeral);
                }
                default:
                {
                    return await CreateScriptInfoMessage(script, advanced, hasForward, hasBack, isEphemeral, subPage);
                }
            }
        }
        private static async Task<DiscordMessageBuilder> CreateOrderInfoMessage(ScriptFull script, bool first, bool advanced, ulong? serverId, bool hasForward, bool isEphemeral)
        {
            CustomScriptData custom = script.CustomScript;
            DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("# ").Append(Formatter.Sanitize(script.Script.Name));
            if (script.Script.IsCustom)
            {
                if (!string.IsNullOrEmpty(custom.Author))
                {
                    newString.AppendLine().Append("## by ").Append(Formatter.Sanitize(custom.Author));
                }
            }
            else if (advanced)
            {
                newString.AppendLine().Append("-# ").Append(script.Script.Id);
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordThumbnailComponent(script.Script.Logo.ToString())));
            List<DiscordButtonComponent> buttons = [new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCScriptViewBack", string.Empty, emoji: new("⏪")), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCScriptViewForward", string.Empty, !hasForward, new("⏩"))];
            newString.Clear().AppendLine();
            if (first)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCScriptViewOtherOrder", "Other Order"));
                newString.AppendLine("## First Night Order");
            }
            else
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCScriptViewFirstOrder", "First Order"));
                newString.AppendLine("## Other Night Order");
            }
            string[] customNightOrder = first ? custom?.FirstNight : custom?.OtherNight;
            if (customNightOrder == null)
            {
                List<Character> characters = [.. (await script.GetAllCharacters()).Values.SelectMany(x => x)];
                if (first)
                {
                    characters.Sort(Character.FirstNightComparison);
                }
                else
                {
                    characters.Sort(Character.OtherNightComparison);
                }
                characters.RemoveAll(x => int.IsNegative(x.GetNightOrder(first)));
                int dawnIndex = await DataStorage.GetOrderOf(first, "dawn");
                int minionIndex = await DataStorage.GetFirstOrderOf("minioninfo");
                int demonIndex = await DataStorage.GetFirstOrderOf("demoninfo");
                int duskIndex = await DataStorage.GetOrderOf(first, "dusk");
                bool preDawn = true;
                bool preMinion = true;
                bool preDemon = true;
                bool preDusk = true;
                int indexShift = 0;
                if (advanced)
                {
                    List<DiscordLinkButtonComponent> links = null;
                    if (script.Script.Almanac != null)
                    {
                        links ??= [];
                        links.Add(new(script.Script.Almanac.ToString(), "Almanac"));
                    }
                    if (script.Script.IsCustom && custom.Background != null)
                    {
                        links ??= [];
                        links.Add(new(custom.Background.ToString(), "Background"));
                    }
                    if (links != null)
                    {
                        components.Add(new DiscordActionRowComponent(links));
                    }
                    components.Add(new DiscordSeparatorComponent(true));
                    List<string> orderItems = [..characters.Select(x => x.GetNightOrder(first) + " **" + x.Name + "**\n" + x.GetNightOrderReminder(first).Replace(". ", ".\n"))];
                    for (int i = 0; i < characters.Count; i++)
                    {
                        Character character = characters[i];
                        int index = character.GetNightOrder(first);
                        if (preDusk && index > duskIndex)
                        {
                            preDusk = false;
                            orderItems.Insert(i + indexShift, duskIndex + " **" + "**Dusk**" + "**\n" + "Begin the Night.");
                            indexShift++;
                        }
                        if (first)
                        {
                            if (preMinion && index > minionIndex)
                            {
                                preMinion = false;
                                orderItems.Insert(i + indexShift, minionIndex + " **" + "**Minion Info**" + "**\n" + "Wake all Minions.\nShow the **THIS IS THE DEMON** token.\nPoint to the Demon.");
                                indexShift++;
                            }
                            if (preDemon && index > demonIndex)
                            {
                                preDemon = false;
                                orderItems.Insert(i + indexShift, demonIndex + " **" + "**Demon Info**" + "**\n" + "Wake the Demon.\nShow the **THESE ARE YOUR MINIONS** token.\nPoint to all Minions.\nShow **THESE CHARACTERS ARE NOT IN PLAY** and three bluffs.");
                                indexShift++;
                            }
                        }
                        if (preDawn && index > dawnIndex)
                        {
                            preDawn = false;
                            orderItems.Insert(i + indexShift, dawnIndex + " **" + "**Dawn**" + "**\n" + "Begin the Day.");
                            break;
                        }
                    }
                    if (preDusk)
                    {
                        orderItems.Add(duskIndex + " **" + "**Dusk**" + "**\n" + "Begin the Night.");
                    }
                    if (first)
                    {
                        if (preMinion)
                        {
                            orderItems.Add(minionIndex + " **" + "**Minion Info**" + "**\n" + "Wake all Minions.\nShow the **THIS IS THE DEMON** token.\nPoint to the Demon.");
                        }
                        if (preDemon)
                        {
                            orderItems.Add(demonIndex + " **" + "**Demon Info**" + "**\n" + "Wake the Demon.\nShow the **THESE ARE YOUR MINIONS** token.\nPoint to all Minions.\nShow **THESE CHARACTERS ARE NOT IN PLAY** and three bluffs.");
                        }
                    }
                    if (preDawn)
                    {
                        orderItems.Add(dawnIndex + " **" + "**Dawn**" + "**\n" + "Begin the Day.");
                    }
                    newString.AppendJoin("\n\n", orderItems);
                    if (custom?.Bootlegger != null)
                    {
                        buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCScriptViewBootlegger", "Bootlegger"));
                    }
                }
                else
                {
                    components.Add(new DiscordSeparatorComponent(true));
                    characters.RemoveAll(x => x.Team == Team.Traveller);
                    List<string> orderItems = [.. characters.Select(x => x.Name)];
                    for (int i = 0; i < characters.Count; i++)
                    {
                        int index = characters[i].GetNightOrder(first);
                        if (preDusk && index > duskIndex)
                        {
                            preDusk = false;
                            orderItems.Insert(i + indexShift, "**Dusk**");
                            indexShift++;
                        }
                        if (first)
                        {
                            if (preMinion && index > minionIndex)
                            {
                                preMinion = false;
                                orderItems.Insert(i + indexShift, "**Minion Info**");
                                indexShift++;
                            }
                            if (preDemon && index > demonIndex)
                            {
                                preDemon = false;
                                orderItems.Insert(i + indexShift, "**Demon Info**");
                                indexShift++;
                            }
                        }
                        if (preDawn && index > dawnIndex)
                        {
                            preDawn = false;
                            orderItems.Insert(i + indexShift, "**Dawn**");
                            indexShift++;
                            break;
                        }
                    }
                    if (preDusk)
                    {
                        orderItems.Add("**Dusk**");
                    }
                    if (first)
                    {
                        if (preMinion)
                        {
                            orderItems.Add("**Minion Info**");
                        }
                        if (preDemon)
                        {
                            orderItems.Add("**Demon Info**");
                        }
                    }
                    if (preDawn)
                    {
                        orderItems.Add("**Dawn**");
                    }
                    newString.AppendJoin('\n', orderItems);
                }
            }
            else if (advanced)
            {
                List<string> orderItems = [];
                for (int i = 0; i < customNightOrder.Length; i++)
                {
                    string item = customNightOrder[i];
                    Character character = await DataStorage.GetAnyCharacter(item, serverId.Value);
                    if (character == null || character.Empty)
                    {
                        orderItems.Add(item.NightOrderEntryString());
                        continue;
                    }
                    orderItems.Add(character.Name);
                }
            }
            else
            {
                List<string> orderItems = [];
                for (int i = 0; i < customNightOrder.Length; i++)
                {
                    string item = customNightOrder[i];
                    Character character = await DataStorage.GetAnyCharacter(item, serverId.Value);
                    if (character == null || character.Empty)
                    {
                        orderItems.Add(item switch
                        {
                            "dusk" => "Dusk**\nBegin the Night.",
                            "minioninfo" => "Minion Info**\nWake all Minions.\nShow the **THIS IS THE DEMON** token.\nPoint to the Demon.",
                            "demoninfo" => "Demon Info**\nWake the Demon.\nShow the **THESE ARE YOUR MINIONS** token.\nPoint to all Minions.\nShow **THESE CHARACTERS ARE NOT IN PLAY** and three bluffs.",
                            "dawn" => "Dawn\nBegin the Day.",
                            _ => item
                        });
                        continue;
                    }
                    orderItems.Add(i + " **" + character.Name + "**\n" + (first ? character.FirstNightReminder : character.OtherNightReminder).Replace(". ", ".\n"));
                }
            }
            components.Add(new DiscordTextDisplayComponent(newString.ToString()));
            components.Add(new DiscordSeparatorComponent(true));
            string advancedToggle = "Advanced";
            if (advanced)
            {
                advancedToggle = "Basic";
            }
            buttons.Add(new(DiscordButtonStyle.Danger, "deBOTCScriptViewAdvanced", advancedToggle));
            components.Add(new DiscordActionRowComponent(buttons));
            builder.AddContainerComponent(new(components, color: DeBUtils.Script));
            if (isEphemeral)
            {
                return builder;
            }
            return builder.AddActionRowComponent(new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCScriptViewDelete", "Delete"));
        }
        private static DiscordMessageBuilder CreateBootleggerInfoMessage(ScriptFull script, bool hasForward, bool isEphemeral)
        {
            DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
            List<DiscordComponent> components = [];
            CustomScriptData custom = script.CustomScript;
            StringBuilder newString = new StringBuilder("# ").Append(Formatter.Sanitize(custom.Name));
            if (!string.IsNullOrEmpty(custom.Author))
            {
                newString.AppendLine().Append("## by ").Append(Formatter.Sanitize(custom.Author));
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordThumbnailComponent(custom.Logo.ToString())));
            newString.Clear();
            List<DiscordLinkButtonComponent> links = null;
            if (custom.Almanac != null)
            {
                links ??= [];
                links.Add(new(custom.Almanac.ToString(), "Almanac"));
            }
            if (custom.Background != null)
            {
                links ??= [];
                links.Add(new(custom.Background.ToString(), "Background"));
            }
            if (links != null)
            {
                components.Add(new DiscordActionRowComponent(links));
            }
            components.Add(new DiscordSeparatorComponent(true));
            newString.Append("## Bootlegger Rule");
            if (custom.Bootlegger.Length > 1)
            {
                newString.Append('s');
            }
            newString.AppendLine();
            for (int i = 0; i < custom.Bootlegger.Length; i++)
            {
                newString.AppendLine(custom.Bootlegger[i].Replace(". ", ".\n"));
            }
            components.Add(new DiscordTextDisplayComponent(newString.Remove(newString.Length - 1, 1).ToString()));
            components.Add(new DiscordSeparatorComponent(true));
            components.Add(new DiscordActionRowComponent([new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCScriptViewBack", string.Empty, emoji: new("⏪")), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCScriptViewForward", string.Empty, !hasForward, new("⏩")), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCScriptViewFirstOrder", "First Order"), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCScriptViewOtherOrder", "Other Order")]));
            builder.AddContainerComponent(new(components, color: DeBUtils.Script));
            if (isEphemeral)
            {
                return builder;
            }
            return builder.AddActionRowComponent(new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCScriptViewDelete", "Delete"));
        }
        private static async Task<DiscordMessageBuilder> CreateScriptInfoMessage(ScriptFull script, bool advanced, bool hasForward, bool hasBack, bool isEphemeral, int subPage)
        {
            CustomScriptData custom = script.CustomScript;
            DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("# ").Append(Formatter.Sanitize(script.Script.Name));
            if (script.Script.IsCustom)
            {
                if (!string.IsNullOrEmpty(custom.Author))
                {
                    newString.AppendLine().Append("## by ").Append(Formatter.Sanitize(custom.Author));
                }
            }
            else if (advanced)
            {
                newString.AppendLine().Append("-# ").Append(script.Script.Id);
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordThumbnailComponent(script.Script.Logo.ToString())));
            string advancedToggle = "Advanced";
            List<DiscordButtonComponent> buttons = [new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCScriptViewFirstOrder", "First Order"), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCScriptViewOtherOrder", "Other Order")];
            newString.Clear();
            Dictionary<Team, List<Character>> characters = await script.GetAllCharacters();
            List<DiscordButtonComponent> pageButtons = [new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCScriptViewBack", string.Empty, !hasBack, new("⏪")), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCScriptViewForward", string.Empty, !hasForward, new("⏩"))];
            if (advanced)
            {
                List<DiscordLinkButtonComponent> links = null;
                if (script.Script.Almanac != null)
                {
                    links ??= [];
                    links.Add(new(script.Script.Almanac.ToString(), "Almanac"));
                }
                if (custom?.Background != null)
                {
                    links ??= [];
                    links.Add(new(custom.Background.ToString(), "Background"));
                }
                if (links != null)
                {
                    components.Add(new DiscordActionRowComponent(links));
                }
                components.Add(new DiscordSeparatorComponent(true));
                advancedToggle = "Basic";
                int total = 0;
                int limit = 5;
                int startIndex = subPage * limit;
                List<Character> chosenList = null;
                bool found = false;
                bool last = true;
                for (Team i = Team.Townsfolk; i <= Team.Loric; i++)
                {
                    if (!characters.TryGetValue(i, out List<Character> checkList) || checkList.Count == 0)
                    {
                        continue;
                    }
                    total += checkList.Count;
                    if (found)
                    {
                        last = false;
                        continue;
                    }
                    if (startIndex < checkList.Count)
                    {
                        chosenList = characters[i];
                        newString.Append("## ").Append(chosenList.Count).Append(' ').Append(i);
                        if (chosenList.Count > 1 && i > Team.Townsfolk && i < Team.Fabled)
                        {
                            newString.Append('s');
                        }
                        components.Add(new DiscordTextDisplayComponent(newString.ToString()));
                        found = true;
                        continue;
                    }
                    int remainder = checkList.Count % limit;
                    int subtractor = checkList.Count;
                    if (remainder > 0)
                    {
                        subtractor += limit - remainder;
                    }
                    startIndex -= subtractor;
                }
                int endAt = Math.Min(startIndex + limit, chosenList.Count);
                for (int i = startIndex; i < endAt; i++)
                {
                    Character character = chosenList[i];
                    components.Add(new DiscordSectionComponent(character.Name, new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCScriptViewCharacter" + character.Id, "Character")));
                }
                components.Add(new DiscordSeparatorComponent(true));
                if (custom?.Bootlegger != null)
                {
                    buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCScriptViewBootlegger", "Bootlegger"));
                }
                if (total > limit)
                {
                    pageButtons.Add(new(DiscordButtonStyle.Primary, "deBOTCScriptViewPageBack", "Page " + subPage, subPage == 0));
                    pageButtons.Add(new(DiscordButtonStyle.Primary, "deBOTCScriptViewPageNext", "Page " + (subPage + 2), last && endAt == chosenList.Count));
                }
            }
            else
            {
                components.Add(new DiscordSeparatorComponent(true));
                for (Team i = Team.Townsfolk; i <= Team.Loric; i++)
                {
                    Team team = i;
                    if (!characters.TryGetValue(team, out List<Character> teamList) || teamList.Count == 0)
                    {
                        continue;
                    }
                    newString.Clear().Append("## ").Append(teamList.Count).Append(' ').Append(team);
                    if (teamList.Count > 1 && i > Team.Townsfolk && i < Team.Fabled)
                    {
                        newString.Append('s');
                    }
                    newString.AppendLine();
                    for (int j = 0; j < teamList.Count; j++)
                    {
                        newString.AppendLine(teamList[j].Name);
                    }
                    components.Add(new DiscordTextDisplayComponent(newString.Remove(newString.Length - 1, 1).ToString()));
                    components.Add(new DiscordSeparatorComponent(true));
                }
            }
            buttons.Add(new(DiscordButtonStyle.Danger, "deBOTCScriptViewAdvanced", advancedToggle));
            components.Add(new DiscordActionRowComponent(buttons));
            components.Add(new DiscordActionRowComponent(pageButtons));
            builder.AddContainerComponent(new(components, color: DeBUtils.Script));
            if (isEphemeral)
            {
                return builder;
            }
            return builder.AddActionRowComponent(new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCScriptViewDelete", "Delete"));
        }
        public override readonly bool Equals(object obj)
        {
            return obj is PageInfo page && Type == page.Type && Advanced == page.Advanced && SubPage == page.SubPage;
        }
        public static bool operator == (PageInfo left, PageInfo right)
        {
            return left.Equals(right);
        }
        public static bool operator != (PageInfo left, PageInfo right)
        {
            return !left.Equals(right);
        }
        public override readonly int GetHashCode()
        {
            return Type.GetHashCode() + Advanced.GetHashCode() + SubPage.GetHashCode();
        }
    }
    internal ulong Id { get; } = message.Id;
    internal ulong ChannelId { get; } = message.ChannelId;
    internal ulong ServerId { get; } = message.Channel.GuildId.Value;
    internal string Script { get; } = script.Script.Name;
    internal string Author { get; } = script.CustomScript?.Author;
    internal bool Ephemeral { get; } = message.Flags.HasValue && message.Flags.Value.HasFlag(DiscordMessageFlags.Ephemeral);
    private List<PageInfo> BackPages { get; } = [new()];
    private int PageIndex { get; set; } = 0;
    internal PageInfo Current => BackPages[PageIndex];
    private bool HasForward => PageIndex < BackPages.Count - 1;
    private bool HasBack => BackPages.Count > 0 && PageIndex > 0;
    internal static async Task<DiscordMessageBuilder> InitialMessage(ScriptFull script, bool isEphemeral, ulong? serverId = null)
    {
        return await PageInfo.CreateInfoMessage(PageType.None, script, false, serverId, isEphemeral);
    }
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        ServerInfo info = DeBOTCBot.Servers[args.Guild.Id];
        ScriptInfoBuilder scriptInfoBuilder = await info.GetScriptInfoBuilder(args.Message.Id) ?? throw new KeyNotFoundException($"Could not find script info builder with ID \"{args.Message.Id}\"!");
        bool update = false;
        PageInfo page = scriptInfoBuilder.Current;
        switch (id)
        {
            case "FirstOrder":
            {
                scriptInfoBuilder.NewPage(page.NewTypePage(PageType.FirstOrder));
                update = true;
                break;
            }
            case "OtherOrder":
            {
                scriptInfoBuilder.NewPage(page.NewTypePage(PageType.OtherOrder));
                update = true;
                break;
            }
            case "Bootlegger":
            {
                scriptInfoBuilder.NewPage(page.NewTypePage(PageType.Bootlegger));
                update = true;
                break;
            }
            case "Back":
            {
                scriptInfoBuilder.PageIndex--;
                update = true;
                break;
            }
            case "Forward":
            {
                scriptInfoBuilder.PageIndex++;
                update = true;
                break;
            }
            case "PageBack":
            {
                scriptInfoBuilder.NewPage(page.NewSubPage(false));
                update = true;
                break;
            }
            case "PageNext":
            {
                scriptInfoBuilder.NewPage(page.NewSubPage(true));
                update = true;
                break;
            }
            case "Advanced":
            {
                scriptInfoBuilder.NewPage(page.NewAdvancedPage(!page.Advanced));
                update = true;
                break;
            }
            case "Delete":
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
                if (args.Interaction.User is not DiscordMember member || !member.Permissions.HasPermission(DiscordPermission.ManageMessages))
                {
                    await args.Interaction.CreateFollowupMessageAsync(new DiscordFollowupMessageBuilder().AsEphemeral().WithContent("You do not have permission to delete this message!"));
                    break;
                }
                await args.Message.DeleteAsync();
                break;
            }
            default:
            {
                if (id.StartsWith("Character"))
                {
                    Character character = await DataStorage.GetAnyCharacter(id["Character".Length..], args.Guild.Id);
                    if (character == null)
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Character \"{id["Character".Length..]}\" could not be found!").AsEphemeral());
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterInfoBuilder.InitialMessage(character, true)).AsEphemeral());
                    DiscordMessage message = await args.Interaction.GetOriginalResponseAsync();
                    await info.AddCharacterInfoBuilder(message.Id, new(message, character), true);
                    break;
                }
                throw new ArgumentException("Button ID was invalid!", id);
            }
        }
        if (!update)
        {
            return false;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await scriptInfoBuilder.GetUpdatedResponse());
        return false;
    }
    private void NewPage(PageInfo newPage)
    {
        int lastPage = PageIndex - 1;
        if (HasBack && BackPages[lastPage] == newPage)
        {
            PageIndex = lastPage;
            return;
        }
        bool notLast = HasForward;
        PageIndex++;
        if (notLast && BackPages[PageIndex] != newPage)
        {
            BackPages.RemoveRange(PageIndex, BackPages.Count - PageIndex);
        }
        BackPages.Add(newPage);
    }
    private async Task<DiscordInteractionResponseBuilder> GetUpdatedResponse()
    {
        return new DiscordInteractionResponseBuilder(await GetUpdatedMessage()).AsEphemeral(Ephemeral);
    }
    private async Task<DiscordMessageBuilder> GetUpdatedMessage()
    {
        return await Current.CreateInfoMessage(this);
    }
}
internal class GameInfoBuilder(DiscordMessage message, GameInfo gameInfo, int interval, int? timeOverride = null)
{
    internal ulong Id { get; } = message.Id;
    internal ulong ChannelId { get; } = message.ChannelId;
    internal GameInfo Game { get; private set; } = gameInfo;
    internal int Interval { get; private set; } = interval;
    internal int Time { get; set; } = timeOverride ?? interval;
    internal bool DoUpdate { get; } = !message.Flags.HasValue || !message.Flags.Value.HasFlag(DiscordMessageFlags.Ephemeral);
    internal ConcurrentDictionary<ulong, int> PlayerPings { get; } = [];
    internal List<DiscordMessage> Replies { get; } = [];
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        bool modal = false;
        ServerInfo info = DeBOTCBot.Servers[args.Guild.Id];
        GameInfoBuilder gameInfoBuilder = await info.GetGameInfoBuilder(args.Message.Id) ?? throw new KeyNotFoundException($"Could not find game info builder with ID \"{args.Message.Id}\"!");
        switch (id)
        {
            case "Ping":
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, await CreatePingModal(info, args.User.Id, gameInfoBuilder.Id));
                modal = true;
                break;
            }
            case "Timer":
            {
                DiscordMember member = args.User as DiscordMember;
                if (member == null || !member.Permissions.HasPermission(DiscordPermission.ManageMessages))
                {
                    await args.Interaction.CreateFollowupMessageAsync(new DiscordFollowupMessageBuilder(new DiscordMessageBuilder().WithContent("Only members with the ManageMessages permission can edit the timer!")).AsEphemeral());
                    break;
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateTimerModal(gameInfoBuilder.Id));
                modal = true;
                break;
            }
            case "Delete":
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);
                if (args.User is not DiscordMember member || !member.Permissions.HasPermission(DiscordPermission.ManageMessages))
                {
                    await args.Interaction.CreateFollowupMessageAsync(new DiscordFollowupMessageBuilder(new DiscordMessageBuilder().WithContent("Only members with the ManageMessages permission can delete this message!")).AsEphemeral());
                    break;
                }
                DeBOTCBot.DeleteQueue.Enqueue(args.Message);
                break;
            }
            default:
            {
                if (id.StartsWith("Script"))
                {
                    string[] parts = id["Script".Length..].Split('_');
                    string author = null;
                    if (parts.Length > 1)
                    {
                        author = parts[1];
                    }
                    ScriptFull script = await DataStorage.GetAnyScript(parts[0], args.Guild.Id, author);
                    if (script == null || !script.IsValid)
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Could not find this script!").AsEphemeral());
                        return modal;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await ScriptInfoBuilder.InitialMessage(script, true, script.Script.IsCustom ? args.Guild.Id : null)).AsEphemeral());
                    DiscordMessage message = await args.Interaction.GetOriginalResponseAsync();
                    await info.AddScriptInfoBuilder(message.Id, new(message, script), true);
                    return modal;
                }
                throw new ArgumentException($"Button with ID \"{id}\" was invalid!", id);
            }
        }
        return modal;
    }
    internal static async Task Modal(ModalSubmittedEventArgs args, string id)
    {
        ServerInfo info = DeBOTCBot.Servers[args.Interaction.GuildId.Value];
        GameInfoBuilder gameInfoBuilder;
        ulong messageId;
        if (id.StartsWith("Timer"))
        {
            if (!ulong.TryParse(id["Timer".Length..], out messageId) || !args.Values.TryGetValue("deBOTCGameInfoModalTimerTime", out TextInputModalSubmission modalTime) || !int.TryParse(modalTime.Value, out int timerInterval) || !args.Values.TryGetValue("deBOTCGameInfoModalTimerUnit", out RadioGroupModalSubmission unitModal))
            {
                info.LogDebug("Timer was invalid from modal with ID \"{arg0}\" by user with ID \"{arg1}\"", id, args.Interaction.User.Id);
                return;
            }
            gameInfoBuilder = await info.GetGameInfoBuilder(messageId) ?? throw new KeyNotFoundException($"Could not find game info builder with ID \"{messageId}\"!");
            if (unitModal.Value == "m")
            {
                timerInterval *= 60;
            }
            timerInterval = Math.Max(timerInterval, 120);
            gameInfoBuilder.Interval = timerInterval;
            await DataStorage.SetGameMessageInfoInterval(gameInfoBuilder.Id, gameInfoBuilder.Interval);
            if (gameInfoBuilder.Time <= timerInterval)
            {
                return;
            }
            gameInfoBuilder.Time = timerInterval;
            return;
        }
        if (id.StartsWith("Ping"))
        {
            string[] pingParts = id["Ping".Length..].Split('|');
            if (pingParts.Length != 2 || !ulong.TryParse(pingParts[0], out messageId) || !ulong.TryParse(pingParts[1], out ulong userId))
            {
                info.Logger.LogWarning("Ping modal ID \"{arg0}\", sent by user with ID \"{arg1}\", was invalid!", id, args.Interaction.User.Id);
                return;
            }
            gameInfoBuilder = await info.GetGameInfoBuilder(messageId) ?? throw new KeyNotFoundException($"Could not find game info builder with ID \"{messageId}\"!");
            if (args.Values.TryGetValue("deBOTCGameInfoModalPingCancel", out CheckboxModalSubmission modalCancel) && modalCancel.Value)
            {
                gameInfoBuilder.PlayerPings.TryRemove(userId, out _);
                return;
            }
            if (!args.Values.TryGetValue("deBOTCGameInfoModalPingCount", out TextInputModalSubmission modalCount) || !int.TryParse(modalCount.Value, out int playerCount))
            {
                info.LogDebug("Ping count was invalid from modal with ID \"{arg0}\" by user with ID \"{arg1}\"", id, args.Interaction.User.Id);
                return;
            }
            if (!gameInfoBuilder.PlayerPings.TryAdd(userId, playerCount))
            {
                gameInfoBuilder.PlayerPings[userId] = playerCount;
            }
            await gameInfoBuilder.PingPlayers(info);
            return;
        }
    }
    internal static async Task<DiscordMessageBuilder> CreateGameInfoMessage(GameInfo gameInfo, ulong serverId, bool withButtons = false)
    {
        DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
        StringBuilder newString = new StringBuilder("-# ").AppendLine(Formatter.Sanitize(gameInfo.language)).Append("# ").Append(Formatter.Sanitize(gameInfo.sessionId).Replace("%20", " "));
        List<DiscordComponent> components = [];
        if (gameInfo.Empty)
        {
            if (string.IsNullOrWhiteSpace(gameInfo.sessionId))
            {
                DiscordTextDisplayComponent text = new("# Something went wrong!");
                if (withButtons)
                {
                    components.Add(new DiscordSectionComponent(text, new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCGameInfoDelete", string.Empty, emoji: new("🗑️"))));
                }
                else
                {
                    components.Add(text);
                }
                return builder.AddContainerComponent(new(components, color: DiscordColor.Gold));
            }
            newString.Append("Lobby Closed!");
            components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent(newString.ToString()), new DiscordLinkButtonComponent("https://botc.app/join/" + gameInfo.sessionId, string.Empty, emoji: new("🎮"))));
        }
        else
        {
            string editionIsolated;
            string authorIsolated = null;
            if (gameInfo.edition.StartsWith("Custom Script"))
            {
                string editionString = gameInfo.edition;
                editionString = editionString[(editionString.IndexOf('(') + 1)..^1];
                string[] editionSplit = editionString.Split(" by ");
                editionIsolated = editionSplit[0];
                if (editionSplit.Length > 1)
                {
                    authorIsolated = editionSplit[1];
                }
            }
            else
            {
                editionIsolated = gameInfo.edition;
            }
            if (await DataStorage.AnyScriptExists(editionIsolated, serverId, authorIsolated))
            {
                components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordLinkButtonComponent("https://botc.app/join/" + gameInfo.sessionId, string.Empty, emoji: new("🎮"))));
                newString.Clear().Append("## ").Append(editionIsolated);
                if (authorIsolated != null)
                {
                    newString.Append("\n-# by ").Append(authorIsolated);
                }
                string buttonId = "deBOTCGameInfoScript" + editionIsolated;
                if (authorIsolated != null)
                {
                    buttonId += '_' + authorIsolated;
                }
                components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Primary, buttonId, "View")));
            }
            else
            {
                newString.Append("\n## ").Append(editionIsolated);
                if (authorIsolated != null)
                {
                    newString.Append("\n-# by ").Append(authorIsolated);
                }
                components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordLinkButtonComponent("https://botc.app/join/" + gameInfo.sessionId, string.Empty, emoji: new("🎮"))));
            }
            components.Add(new DiscordSeparatorComponent(true, DiscordSeparatorSpacing.Large));
            components.Add(new DiscordTextDisplayComponent("\n## " + gameInfo.phase));
            components.Add(new DiscordSeparatorComponent());
            newString.Clear();
            if (gameInfo.storytellers.Length == 0)
            {
                newString.Append("**No Storyteller!**");
            }
            else
            {
                newString.Append("**");
                if (gameInfo.storytellers.Length > 1)
                {
                    newString.Append(gameInfo.storytellers.Length).Append(" Storytellers");
                }
                else
                {
                    newString.Append("Storyteller");
                }
                newString.Append(" - **").AppendJoin(", ", gameInfo.storytellers.Select(Formatter.Sanitize));
            }
            components.AddRange(
            [
                new DiscordTextDisplayComponent(newString.ToString()),
                new DiscordSeparatorComponent()
            ]);
            newString.Clear();
            if (gameInfo.players.Length == 0)
            {
                newString.Append("**No Players!**");
            }
            else
            {
                newString.Append("**");
                if (gameInfo.players.Length > 1)
                {
                    newString.Append(gameInfo.players.Length).Append(" Players");
                }
                else
                {
                    newString.Append("Player");
                }
                newString.Append(": **\n ").AppendJoin("\n ", gameInfo.players.Select(x => Formatter.Sanitize(x.ToString())));
            }
            components.Add(new DiscordTextDisplayComponent(newString.ToString()));
            if (gameInfo.spectators.Length > 0)
            {
                components.Add(new DiscordSeparatorComponent());
                newString.Clear().Append("\n-# ");
                if (gameInfo.spectators.Length > 1)
                {
                    newString.Append(gameInfo.spectators.Length).Append(" Spectators");
                }
                else
                {
                    newString.Append("Spectator");
                }
                newString.Append(" - ").AppendJoin(", ", gameInfo.spectators.Select(Formatter.Sanitize));
                components.Add(new DiscordTextDisplayComponent(newString.ToString()));
            }
        }
        if (withButtons)
        {
            components.Add(new DiscordActionRowComponent([new DiscordButtonComponent(DiscordButtonStyle.Success, "deBOTCGameInfoPing", string.Empty, emoji: new DiscordComponentEmoji("🔔")), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCGameInfoTimer", string.Empty, emoji: new DiscordComponentEmoji("⏲️")), new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCGameInfoDelete", string.Empty, emoji: new("🗑️"))]));
        }
        return builder.AddContainerComponent(new(components, color: DiscordColor.Gold));
    }
    internal static async Task<DiscordModalBuilder> CreatePingModal(ServerInfo info, ulong userId, ulong messageId)
    {
        GameInfoBuilder gameInfoBuilder = await info.GetGameInfoBuilder(messageId) ?? throw new KeyNotFoundException($"Failed to create ping modal, could not find game info builder with ID \"{messageId}\"!");
        bool noPing = !gameInfoBuilder.PlayerPings.ContainsKey(userId);
        DiscordModalBuilder builder = new DiscordModalBuilder().WithTitle("Mention Me").WithCustomId("deBOTCGameInfoModalPing" + messageId + '|' + userId).AddTextInput(new("deBOTCGameInfoModalPingCount", "7", required: noPing, min_length: 1, max_length: 2), "Players Seated", "Request a ping for when, at least, this number of players are seated.\n\nThis ping only occurs once");
        if (noPing)
        {
            return builder;
        }
        return builder.AddCheckbox(new("deBOTCGameInfoModalPingCancel"), "Cancel ping?");
    }
    internal static DiscordModalBuilder CreateTimerModal(ulong messageId)
    {
        return new DiscordModalBuilder().WithTitle("Timer Interval").WithCustomId("deBOTCGameInfoModalTimer" + messageId).AddTextInput(new("deBOTCGameInfoModalTimerTime", "Minimum of 120 seconds (2 minutes)...", "120", min_length: 1), "Seconds/Minutes", "Set the interval by which the lobby information is updated").AddRadioGroup(new("deBOTCGameInfoModalTimerUnit", [new("s", "Seconds"), new("m", "Minutes", selectedByDefault: true)], true), "Unit of Time");
    }
    internal async Task<int> UpdateGameInfo(ServerInfo info)
    {
        int pings = 0;
        try
        {
            Game = await GameInfo.GetGameInfo(Game.sessionId);
            DiscordMessage message = await (await info.GetServer()).Channels[ChannelId].GetMessageAsync(Id);
            await message.ModifyAsync(await CreateGameInfoMessage(Game, info.GuildId, DoUpdate));
            pings = await PingPlayers(info, message);
        }
        catch (Exception exception)
        {
            info.Logger.LogError(exception, "Something welt wrong while trying to update information about BOTC lobby \"{arg0}\"", Game.sessionId);
        }
        return pings;
    }
    internal async Task<int> PingPlayers(ServerInfo info, DiscordMessage messageOptional = null)
    {
        int pings = 0;
        List<ulong> toPing = [];
        try
        {
            int seated = Game.players.Length;
            foreach (KeyValuePair<ulong, int> pair in PlayerPings)
            {
                if (pair.Value > seated)
                {
                    continue;
                }
                toPing.Add(pair.Key);
            }
            if (toPing.Count == 0 || Game.Empty)
            {
                return pings;
            }
            if (messageOptional == null)
            {
                try
                {
                    messageOptional = await (await (await info.GetServer()).GetChannelAsync(ChannelId)).GetMessageAsync(Id);
                }
                catch
                {
                    return pings;
                }
            }
            IMention[] mentions = new IMention[toPing.Count];
            for (int i = 0; i < toPing.Count; i++)
            {
                ulong userId = toPing[i];
                mentions[i] = new UserMention(userId);
                PlayerPings.TryRemove(userId, out _);
            }
            DiscordMessage reply = await messageOptional.RespondAsync(new DiscordMessageBuilder().WithContent(new StringBuilder("<@").AppendJoin(">, <@", toPing).Append('>').ToString()).WithAllowedMentions(mentions));
            Replies.Add(reply);
            await DataStorage.AddGameMessageInfoReply(Id, reply.Id);
            pings = toPing.Count;
        }
        catch (Exception exception)
        {
            info.Logger.LogError(exception, "Something went wrong while trying to ping \"{arg0}\" users!", toPing.Count);
        }
        return pings;
    }
}
internal class EditScriptBuilder(ulong serverId, ScriptFull script)
{
    internal enum PageType
    {
        Initial,
        None,
        Characters,
        Bootlegger,
        FirstNight,
        OtherNight
    }
    internal readonly struct PageInfo(PageType type = PageType.Initial, int page = 0)
    {
        internal PageType Type { get; } = type;
        internal int SubPage { get; } = page;
        internal PageInfo NewTypePage(PageType newPageType)
        {
            return newPageType == Type ? this : new(newPageType);
        }
        internal PageInfo NewSubPage(bool next)
        {
            return new(Type, next ? SubPage + 1 : SubPage - 1);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(EditScriptBuilder builder)
        {
            return await builder.Current.CreateInfoMessage(builder.Script.CustomScript, builder.Script.VanillaCharacters?.Contains("bootlegger") ?? false, await builder.Script.GetAllCharacters(), builder.Current.Type == PageType.Initial ? builder.ServerId : null, builder.HasForward, builder.HasBack);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(CustomScriptData scriptData, bool hasBootlegger, Dictionary<Team, List<Character>> characters, ulong? serverId = null, bool hasForward = false, bool hasBack = false)
        {
            return await CreateInfoMessage(Type, scriptData, hasBootlegger, characters, serverId, hasForward, hasBack, SubPage);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(PageType type, CustomScriptData scriptData, bool hasBootlegger, Dictionary<Team, List<Character>> characters, ulong? serverId = null, bool hasForward = false, bool hasBack = false, int subPage = 0)
        {
            switch (type)
            {
                case PageType.Characters:
                {
                    return CreateEditScriptCharactersMessage(scriptData, characters, hasForward, hasBack, subPage);
                }
                case PageType.Bootlegger:
                {
                    return CreateEditScriptBootleggerMessage(scriptData, hasForward, hasBack);
                }
                case PageType.FirstNight:
                {
                    return await CreateEditScriptOrderMessage(true, scriptData, [..characters.Values.SelectMany(x => x)], hasForward, hasBack);
                }
                case PageType.OtherNight:
                {
                    return await CreateEditScriptOrderMessage(false, scriptData, [..characters.Values.SelectMany(x => x)], hasForward, hasBack);
                }
                default:
                {
                    return CreateEditScriptMessage(serverId, scriptData, hasBootlegger, characters, hasForward, hasBack);
                }
            }
        }
        private static DiscordMessageBuilder CreateEditScriptMessage(ulong? serverId, CustomScriptData scriptData, bool hasBootlegger, Dictionary<Team, List<Character>> characters, bool hasForward, bool hasBack)
        {
            List<DiscordComponent> components = [];
            List<string> selectOptions = [];
            StringBuilder newString = new();
            if (serverId.HasValue)
            {
                newString.Append('\t').Append(DeBUtils.ScriptCacheId(serverId.Value, scriptData.Name, scriptData.Author));
            }
            string cacheId = newString.ToString();
            components.Add(new DiscordSectionComponent(newString.Clear().Append("## Name\n").Append(Formatter.Sanitize(scriptData.Name)).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditName" + cacheId, "Edit")));
            if (string.IsNullOrEmpty(scriptData.Author))
            {
                selectOptions.Add("Author");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Author").Append(Formatter.Sanitize(scriptData.Author)).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditAuthor" + cacheId, "Edit")));
            }
            if (scriptData.Logo == null)
            {
                selectOptions.Add("Logo");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Logo").Append(Formatter.Sanitize(scriptData.Logo.ToString())).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditLogo" + cacheId, "Edit")));
            }
            components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Hide Title").Append(scriptData.HideTitle).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditHideTitle" + cacheId, "Edit")));
            if (scriptData.Background == null)
            {
                selectOptions.Add("Background");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Background").Append(Formatter.Sanitize(scriptData.Background.ToString())).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditBackground" + cacheId, "Edit")));
            }
            if (scriptData.Almanac == null)
            {
                selectOptions.Add("Almanac");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Almanac").Append(Formatter.Sanitize(scriptData.Almanac.ToString())).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditAlmanac" + cacheId, "Edit")));
            }
            List<DiscordButtonComponent> buttons = [new(DiscordButtonStyle.Secondary, "deBOTCEditScriptBack", string.Empty, !hasBack, new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCEditScriptForward", string.Empty, !hasForward, new("⏩"))];
            if (scriptData.Bootlegger != null)
            {
                newString.Clear().Append("## Bootlegger Rule");
                if (scriptData.Bootlegger.Length > 1)
                {
                    newString.Append("s\n- ").AppendJoin("\n- ", scriptData.Bootlegger);
                }
                else
                {
                    newString.Append("\n- ").Append(scriptData.Bootlegger[0]);
                }
                components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditBootlegger" + cacheId, "Edit")));
            }
            else if (hasBootlegger)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditScriptEditBootlegger" + cacheId, "Bootlegger"));
            }
            else
            {
                selectOptions.Add("Bootlegger");
            }
            if (scriptData.FirstNight == null)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditScriptEditFirstNight" + cacheId, "First Night Order"));
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().Append("## Custom First Night Order\n- ").AppendJoin("\n- ", scriptData.FirstNight).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditFirstNight" + cacheId, "Edit")));
            }
            if (scriptData.OtherNight == null)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditScriptEditOtherNight" + cacheId, "Other Night Order"));
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().Append("## Custom Other Night Order\n- ").AppendJoin("\n- ", scriptData.OtherNight).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditOtherNight" + cacheId, "Edit")));
            }
            newString.Clear().Append("## ");
            if (characters.Count == 0)
            {
                newString.Append("No Characters!");
            }
            else
            {
                int totalIndex = newString.Length;
                int totalCharacters = 0;
                newString.AppendLine(" Characters");
                for (Team i = Team.Townsfolk; i <= Team.Loric; i++)
                {
                    if (characters.TryGetValue(i, out List<Character> teamList))
                    {
                        totalCharacters += teamList.Count;
                        newString.Append("\n**").Append(teamList.Count).Append(' ').Append(i);
                        if (i > Team.Townsfolk && i < Team.Fabled)
                        {
                            newString.Append('s');
                        }
                        newString.Append("**\n- ").AppendJoin("\n- ", teamList.Select(x => x.Name));
                        continue;
                    }
                }
                newString.Insert(totalIndex, totalCharacters);
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptEditCharacters" + cacheId, "Edit")));
            if (selectOptions.Count > 0)
            {
                DiscordSelectComponentOption[] selectOptionComponents = new DiscordSelectComponentOption[selectOptions.Count];
                for (int i = 0; i < selectOptions.Count; i++)
                {
                    string option = selectOptions[i];
                    selectOptionComponents[i] = new(option, option, newString.Clear().Append("Add a new ").Append(option).Append(" to the script").ToString());
                }
                components.Add(new DiscordActionRowComponent([new DiscordSelectComponent("deBOTCEditScriptAdd" + cacheId, "Options to Add", selectOptionComponents)]));
            }
            components.Add(new DiscordActionRowComponent(buttons));
            return new DiscordMessageBuilder().EnableV2Components().AddContainerComponent(new(components, color: DeBUtils.Script));
        }
        private static DiscordMessageBuilder CreateEditScriptCharactersMessage(CustomScriptData scriptData, Dictionary<Team, List<Character>> characters, bool hasForward, bool hasBack, int subPage)
        {
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("## ").Append(Formatter.Sanitize(scriptData.Name));
            if (!string.IsNullOrEmpty(scriptData.Author))
            {
                newString.AppendLine().Append("### by ").Append(Formatter.Sanitize(scriptData.Author));
            }
            components.Add(new DiscordTextDisplayComponent(newString.ToString()));
            components.Add(new DiscordSeparatorComponent(true));
            int total = 0;
            int limit = 8;
            int startIndex = subPage * limit;
            List<Character> chosenList = null;
            bool found = false;
            bool last = true;
            for (Team i = Team.Townsfolk; i <= Team.Loric; i++)
            {
                if (!characters.TryGetValue(i, out List<Character> checkList) || checkList.Count == 0)
                {
                    continue;
                }
                total += checkList.Count;
                if (found)
                {
                    last = false;
                    continue;
                }
                if (startIndex < checkList.Count)
                {
                    chosenList = characters[i];
                    newString.Clear().Append("## ").Append(chosenList.Count).Append(' ').Append(i);
                    if (chosenList.Count > 1 && i > Team.Townsfolk && i < Team.Fabled)
                    {
                        newString.Append('s');
                    }
                    components.Add(new DiscordTextDisplayComponent(newString.ToString()));
                    found = true;
                    continue;
                }
                int remainder = checkList.Count % limit;
                int subtractor = checkList.Count;
                if (remainder > 0)
                {
                    subtractor += limit - remainder;
                }
                startIndex -= subtractor;
            }
            int chosenCount = chosenList == null ? 0 : chosenList.Count;
            int endAt = Math.Min(startIndex + limit, chosenCount);
            if (chosenCount > 0)
            {
                for (int i = startIndex; i < endAt; i++)
                {
                    Character character = chosenList[i];
                    components.Add(new DiscordSectionComponent(character.Name, new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptCharacter" + character.Id, "View")));
                }
            }
            else
            {
                components.Add(new DiscordTextDisplayComponent("No Characters!"));
            }
            components.Add(new DiscordSeparatorComponent(true));
            components.Add(new DiscordActionRowComponent([new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCEditScriptCharacterEdit", "Edit Characters")]));
            List<DiscordButtonComponent> pageButtons = [new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptBack", string.Empty, !hasBack, new("⏪")), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptForward", string.Empty, !hasForward, new("⏩"))];
            if (total > limit)
            {
                pageButtons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditScriptPageBack", "Page " + subPage, subPage == 0));
                pageButtons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditScriptPageNext", "Page " + (subPage + 2), last && endAt == chosenCount));
            }
            pageButtons.Add(new(DiscordButtonStyle.Secondary, "deBOTCEditScriptRefresh", string.Empty, emoji: new("🔄")));
            components.Add(new DiscordActionRowComponent(pageButtons));
            return new DiscordMessageBuilder().EnableV2Components().AddContainerComponent(new(components, color: DeBUtils.Script));
        }
        private static DiscordMessageBuilder CreateEditScriptBootleggerMessage(CustomScriptData scriptData, bool hasForward, bool hasBack)
        {
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("## ").Append(Formatter.Sanitize(scriptData.Name));
            if (!string.IsNullOrEmpty(scriptData.Author))
            {
                newString.AppendLine().Append("### by ").Append(Formatter.Sanitize(scriptData.Author));
            }
            components.Add(new DiscordTextDisplayComponent(newString.ToString()));
            components.Add(new DiscordSeparatorComponent(true));
            newString.Clear();
            string[] bootleggers = scriptData.Bootlegger;
            List<DiscordButtonComponent> buttons = [new(DiscordButtonStyle.Secondary, "deBOTCEditScriptBack", string.Empty, !hasBack, new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCEditScriptForward", string.Empty, !hasForward, new("⏩"))];
            if (bootleggers != null)
            {
                newString.Append("## Bootlegger Rule");
                if (bootleggers.Length > 1)
                {
                    newString.Append('s');
                }
                components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Success, "deBOTCEditScriptBootleggerAdd", "Add", bootleggers.Length == 10)));
                for (int i = 0; i < bootleggers.Length; i++)
                {
                    components.Add(new DiscordSectionComponent(bootleggers[i], new DiscordButtonComponent(DiscordButtonStyle.Secondary, newString.Clear().Append("deBOTCEditScriptBootleggerEdit").Append(i).ToString(), "Edit/Remove")));
                }
            }
            else
            {
                buttons.Add(new(DiscordButtonStyle.Success, "deBOTCEditScriptBootleggerAdd", "Add"));
            }
            buttons.Add(new(DiscordButtonStyle.Danger, "deBOTCEditScriptBootleggerRemove", "Remove Bootlegger"));
            components.Add(new DiscordActionRowComponent(buttons));
            return new DiscordMessageBuilder().EnableV2Components().AddContainerComponent(new(components, color: DeBUtils.Script));
        }
        private static async Task<DiscordMessageBuilder> CreateEditScriptOrderMessage(bool first, CustomScriptData scriptData, List<Character> characters, bool hasForward, bool hasBack)
        {
            List<DiscordComponent> components = [];
            StringBuilder newString = new StringBuilder("## ").Append(Formatter.Sanitize(scriptData.Name));
            if (!string.IsNullOrEmpty(scriptData.Author))
            {
                newString.AppendLine().Append("### by ").Append(Formatter.Sanitize(scriptData.Author));
            }
            components.Add(new DiscordTextDisplayComponent(newString.ToString()));
            components.Add(new DiscordSeparatorComponent(true));
            bool custom = false;
            if ((first && scriptData.FirstNight == null) || (!first && scriptData.OtherNight == null))
            {
                int dawnIndex = await DataStorage.GetOrderOf(first, "dawn");
                int minionIndex = -1;
                int demonIndex = -1;
                int duskIndex = await DataStorage.GetOrderOf(first, "dusk");
                newString.Clear().Append("## ");
                if (first)
                {
                    minionIndex = await DataStorage.GetFirstOrderOf("minioninfo");
                    demonIndex = await DataStorage.GetFirstOrderOf("demoninfo");
                    characters.Sort(Character.FirstNightComparison);
                    newString.Append("First");
                }
                else
                {
                    characters.Sort(Character.OtherNightComparison);
                    newString.Append("Other");
                }
                newString.Append(" Night Order");
                bool preDawn = true;
                bool preMinion = !first;
                bool preDemon = !first;
                bool preDusk = true;
                int actualIndex = 0;
                for (int i = 0; i < characters.Count; i++)
                {
                    Character character = characters[i];
                    int index = character.GetNightOrder(first);
                    if (index == -1)
                    {
                        continue;
                    }
                    if (preDusk && index > duskIndex)
                    {
                        preDusk = false;
                        newString.Append("\n**").Append(actualIndex).Append(" Dusk** (").Append(duskIndex).Append(')');
                        actualIndex++;
                    }
                    if (preMinion && index > minionIndex)
                    {
                        preMinion = false;
                        newString.Append("\n**").Append(actualIndex).Append(" Minion Info** (").Append(minionIndex).Append(')');
                        actualIndex++;
                    }
                    if (preDemon && index > demonIndex)
                    {
                        preDemon = false;
                        newString.Append("\n**").Append(actualIndex).Append(" Demon Info** (").Append(demonIndex).Append(')');
                        actualIndex++;
                    }
                    if (preDawn && index > dawnIndex)
                    {
                        preDawn = false;
                        newString.Append("\n**").Append(actualIndex).Append(" Dawn** (").Append(dawnIndex).Append(')');
                        actualIndex++;
                    }
                    newString.Append("\n**").Append(actualIndex).Append(' ').Append(Formatter.Sanitize(character.Name)).Append("** (").Append(index).Append(')');
                    actualIndex++;
                }
                if (preDusk)
                {
                    newString.Append("\n**").Append(actualIndex).Append(" Dusk** (").Append(duskIndex).Append(')');
                    actualIndex++;
                }
                if (preMinion)
                {
                    newString.Append("\n**").Append(actualIndex).Append(" Minion Info** (").Append(minionIndex).Append(')');
                    actualIndex++;
                }
                if (preDemon)
                {
                    newString.Append("\n**").Append(actualIndex).Append(" Demon Info** (").Append(demonIndex).Append(')');
                    actualIndex++;
                }
                if (preDawn)
                {
                    newString.Append("\n**").Append(actualIndex).Append(" Dawn** (").Append(dawnIndex).Append(')');
                    actualIndex++;
                }
            }
            else
            {
                custom = true;
                newString.Clear().Append("## ");
                string[] order;
                if (first)
                {
                    order = scriptData.FirstNight;
                    newString.Append("First");
                }
                else
                {
                    order = scriptData.OtherNight;
                    newString.Append("Other");
                }
                newString.Append(" Night Order");
                for (int i = 0; i < order.Length; i++)
                {
                    string orderId = order[i];
                    newString.Append("\n**").Append(i).Append(' ').Append(orderId).Append("** (").Append(await DataStorage.GetOrderOf(first, orderId)).Append(')');
                }
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCEditScriptOrderEdit", "Edit All")));
            components.Add(new DiscordActionRowComponent([new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptBack", string.Empty, !hasBack, new("⏪")), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditScriptForward", string.Empty, !hasForward, new("⏩")), new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCEditScriptOrderManipulate", "Edit Entry"), new DiscordButtonComponent(DiscordButtonStyle.Danger, "deBOTCEditScriptOrderReset", "Reset", !custom)]));
            return new DiscordMessageBuilder().EnableV2Components().AddContainerComponent(new(components, color: DeBUtils.Script));
        }
        public override readonly bool Equals(object obj)
        {
            return obj is PageInfo page && Type == page.Type && SubPage == page.SubPage;
        }
        public static bool operator == (PageInfo left, PageInfo right)
        {
            return left.Equals(right);
        }
        public static bool operator != (PageInfo left, PageInfo right)
        {
            return !left.Equals(right);
        }
        public override readonly int GetHashCode()
        {
            return Type.GetHashCode() + SubPage.GetHashCode();
        }
    }
    internal ulong ServerId { get; } = serverId;
    internal ScriptFull Script { get; } = script ?? new(new CustomScriptData("New Script"), null);
    private List<PageInfo> BackPages { get; } = [new()];
    private int PageIndex { get; set; } = 0;
    internal PageInfo Current => BackPages[PageIndex];
    private bool HasForward => PageIndex < BackPages.Count - 1;
    private bool HasBack => BackPages.Count > 0 && PageIndex > 0;
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        if (!DeBOTCBot.Cache.TryGetValue(args.Message.Id, out EditScriptBuilder newScriptBuilder))
        {
            string[] parts = id.Split('\t');
            if (parts.Length < 3)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This script builder may have timed out!").AsEphemeral());
                return false;
            }
            string oldCacheId = '\t' + string.Join('\t', parts[1..]);
            if (!DeBOTCBot.Cache.TryGetValue(oldCacheId, out newScriptBuilder))
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This script builder may have timed out!").AsEphemeral());
                return false;
            }
            DeBOTCBot.Cache.Remove(oldCacheId);
            DeBOTCBot.Cache.Set(args.Message.Id, newScriptBuilder);
            newScriptBuilder.BackPages.Clear();
            newScriptBuilder.BackPages.Add(new(PageType.None));
            id = parts[0];
        }
        ServerInfo info = DeBOTCBot.Servers[args.Guild.Id];
        bool modal = false;
        bool update = false;
        PageInfo page = newScriptBuilder.Current;
        switch (id)
        {
            case "Add":
            {
                string value = args.Values.FirstOrDefault();
                if (string.IsNullOrWhiteSpace(value))
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                    break;
                }
                if (value == "Bootlegger")
                {
                    if (newScriptBuilder.Script.VanillaCharacters.Contains("bootlegger"))
                    {
                        newScriptBuilder.NewPage(page.NewTypePage(PageType.Bootlegger));
                        update = true;
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerNewModal());
                    modal = true;
                    break;
                }
                break;
            }
            case "Back":
            {
                if (newScriptBuilder.BackPages[newScriptBuilder.PageIndex - 1].Type == PageType.Bootlegger && !(newScriptBuilder.Script.VanillaCharacters?.Contains("bootlegger") ?? false))
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerNewModal());
                    modal = true;
                    break;
                }
                newScriptBuilder.PageIndex--;
                update = true;
                break;
            }
            case "Forward":
            {
                if (newScriptBuilder.BackPages[newScriptBuilder.PageIndex + 1].Type == PageType.Bootlegger && !(newScriptBuilder.Script.VanillaCharacters?.Contains("bootlegger") ?? false))
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerNewModal());
                    modal = true;
                    break;
                }
                newScriptBuilder.PageIndex++;
                update = true;
                break;
            }
            case "PageBack":
            {
                newScriptBuilder.NewPage(page.NewSubPage(false));
                update = true;
                break;
            }
            case "PageNext":
            {
                newScriptBuilder.NewPage(page.NewSubPage(true));
                update = true;
                break;
            }
            default:
            {
                if (id.StartsWith("Character"))
                {
                    string characterId = id["Character".Length..];
                    if (characterId == "Edit")
                    {
                        CharacterBrowserBuilder browser = new(info.GuildId, args.Message.Id);
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterBrowserBuilder.PageInfo.CreateInfoMessage(browser)).AsEphemeral());
                        DeBOTCBot.Cache.Set((await args.Interaction.GetOriginalResponseAsync()).Id, browser);
                        break;
                    }
                    Character character = await DataStorage.GetAnyCharacter(characterId, args.Guild.Id);
                    if (character == null)
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Character \"{characterId}\" could not be found!").AsEphemeral());
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterInfoBuilder.InitialMessage(character, true)).AsEphemeral());
                    DiscordMessage characterMessage = await args.Interaction.GetOriginalResponseAsync();
                    await info.AddCharacterInfoBuilder(characterMessage.Id, new(characterMessage, character), true);
                    break;
                }
                if (id.StartsWith("Edit"))
                {
                    string editId = id["Edit".Length..];
                    switch (editId)
                    {
                        case "Characters":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.Characters));
                            update = true;
                            break;
                        }
                        case "Bootlegger":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.Bootlegger));
                            update = true;
                            break;
                        }
                        case "FirstNight":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.FirstNight));
                            update = true;
                            break;
                        }
                        case "OtherNight":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.OtherNight));
                            update = true;
                            break;
                        }
                        case "HideTitle":
                        {
                            await newScriptBuilder.SetScriptHideTitle(!newScriptBuilder.Script.CustomScript.HideTitle);
                            update = true;
                            break;
                        }
                        default:
                        {
                            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateChangeModal(editId, newScriptBuilder.Script.CustomScript));
                            modal = true;
                            break;
                        }
                    }
                    break;
                }
                if (id.StartsWith("Bootlegger"))
                {
                    string bootleggerId = id["Bootlegger".Length..];
                    if (bootleggerId == "Add")
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerAddModal());
                        modal = true;
                        break;
                    }
                    if (bootleggerId == "Remove")
                    {
                        await newScriptBuilder.SetScriptBootlegger(null);
                        await newScriptBuilder.RemoveScriptCharacter("bootlegger");
                        newScriptBuilder.NewPage(page.NewTypePage(PageType.None));
                        update = true;
                        break;
                    }
                    if (!bootleggerId.StartsWith("Edit") || !int.TryParse(bootleggerId["Edit".Length..], out int index))
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerEditModal(index, newScriptBuilder.Script.CustomScript.Bootlegger[index]));
                    modal = true;
                    break;
                }
                if (id.StartsWith("Order"))
                {
                    string orderId = id["Order".Length..];
                    if (orderId == "Edit")
                    {
                        bool first = page.Type == PageType.FirstNight;
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateOrderEditModal(first, await newScriptBuilder.Script.GetDefaultNightOrder(first)));
                        modal = true;
                        break;
                    }
                    if (orderId == "Manipulate")
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateOrderModal(page.Type == PageType.FirstNight));
                        modal = true;
                        break;
                    }
                    if (orderId != "Reset")
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                        break;
                    }
                    if (page.Type == PageType.FirstNight)
                    {
                        await newScriptBuilder.SetScriptFirstNight(null);
                    }
                    else if (page.Type == PageType.OtherNight)
                    {
                        await newScriptBuilder.SetScriptOtherNight(null);
                    }
                    else
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                        break;
                    }
                    update = true;
                    break;
                }
                throw new ArgumentException("Button ID was invalid!", id);
            }
        }
        if (!update)
        {
            return modal;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
        return false;
    }
    internal static async Task Modal(ModalSubmittedEventArgs args, string id)
    {
        ServerInfo info = DeBOTCBot.Servers[args.Interaction.GuildId.Value];
        if (id == "New")
        {
            string failReason = null;
            string name = null;
            if (args.Values.TryGetValue("deBOTCEditScriptModalNewName", out TextInputModalSubmission modalName))
            {
                name = modalName.Value;
            }
            if (!string.IsNullOrWhiteSpace(name))
            {
                string author = null;
                if (args.Values.TryGetValue("deBOTCEditScriptModalNewAuthor", out TextInputModalSubmission modalAuthor))
                {
                    author = modalAuthor.Value;
                }
                else if (args.Values.TryGetValue("deBOTCEditScriptModalNewNickname", out CheckboxModalSubmission modalNickname) && modalNickname.Value)
                {
                    author = (await args.Interaction.Guild.GetMemberAsync(args.Interaction.User.Id))?.Nickname;
                }
                if (await DataStorage.AnyScriptExists(name, info.GuildId, author))
                {
                    failReason = "A script with this combination of name and author already exists!";
                }
                else
                {
                    CustomScriptData newScriptData = new(name, author);
                    ScriptFull newScript = new(newScriptData, null);
                    if (await DataStorage.SetCustomScriptData(info.GuildId, newScriptData.Name, newScriptData.Author))
                    {
                        string cacheId = DeBUtils.ScriptCacheId(info.GuildId, newScriptData.Name, newScriptData.Author);
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await PageInfo.CreateInfoMessage(PageType.Initial, newScriptData, false, await newScript.GetAllCharacters(), info.GuildId)).AsEphemeral());
                        DeBOTCBot.Cache.Set('\t' + cacheId, new EditScriptBuilder(info.GuildId, DeBOTCBot.Cache.Set(cacheId, newScript)), DeBUtils.EphemeralOptions);
                        return;
                    }
                    else
                    {
                        failReason = "Something went wrong while uploading the script to the database!";
                    }
                }
            }
            if (failReason != null)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Failed to add new script! {failReason}").AsEphemeral());
                return;
            }
            DiscordAttachment attachment = null;
            if (args.Values.TryGetValue("deBOTCEditScriptModalNewFile", out FileUploadModalSubmission modalFile))
            {
                attachment = modalFile.UploadedFiles.SingleOrDefault();
            }
            if (attachment?.Url == null)
            {
                failReason = "Attached file was not found!";
            }
            else
            {
                using HttpResponseMessage httpResponse = await DeBOTCBot.ContentHTTP.HTTPResponse(attachment.Url, true);
                if (httpResponse.IsSuccessStatusCode)
                {
                    Stream file = await httpResponse.Content.ReadAsStreamAsync();
                    ScriptFull script = null;
                    try
                    {
                        script = await BOTCData.GetScriptJson(file);
                    }
                    catch (Exception exception)
                    {
                        if (exception is JsonException jsonException)
                        {
                            failReason = jsonException.Message;
                        }
                        else
                        {
                            info.Logger.LogError(exception, "Failed to read script JSON!");
                        }
                    }
                    if (script != null)
                    {
                        CustomScriptData newScriptData = script.CustomScript;
                        if (await DataStorage.CustomScriptExists(newScriptData.Name, info.GuildId, newScriptData.Author) || await DataStorage.SetCustomScriptData(info.GuildId, script))
                        {
                            string cacheId = DeBUtils.ScriptCacheId(info.GuildId, newScriptData.Name, newScriptData.Author);
                            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await PageInfo.CreateInfoMessage(PageType.Initial, newScriptData, script.VanillaCharacters?.Contains("bootlegger") ?? false, await script.GetAllCharacters(), info.GuildId)).AsEphemeral());
                            DeBOTCBot.Cache.Set('\t' + cacheId, new EditScriptBuilder(info.GuildId, DeBOTCBot.Cache.Set(cacheId, script)), DeBUtils.EphemeralOptions);
                            return;
                        }
                        else
                        {
                            failReason = "Something went wrong while uploading the script to the database!";
                        }
                    }
                }
                else
                {
                    failReason = "Attached file was not found!";
                }
            }
            if (failReason != null)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Failed to add new script! {failReason}").AsEphemeral());
            }
            return;
        }
        if (!DeBOTCBot.Cache.TryGetValue(args.Interaction.Message.Id, out EditScriptBuilder newScriptBuilder))
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This script builder may have expired!").AsEphemeral());
            return;
        }
        CustomScriptData scriptData = newScriptBuilder.Script.CustomScript;
        if (id.StartsWith("Bootlegger"))
        {
            string bootleggerId = id["Bootlegger".Length..];
            if (bootleggerId == "New")
            {
                if (args.Values.TryGetValue("deBOTCEditScriptModalBootleggerNewConfirm", out CheckboxModalSubmission confirmModal) && confirmModal.Value)
                {
                    await newScriptBuilder.AddScriptCharacter("bootlegger");
                    newScriptBuilder.NewPage(newScriptBuilder.Current.NewTypePage(PageType.Bootlegger));
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                }
                return;
            }
            if (bootleggerId == "Add")
            {
                if (args.Values.TryGetValue("deBOTCEditScriptModalBootleggerAddRule", out TextInputModalSubmission ruleModal) && !string.IsNullOrWhiteSpace(ruleModal.Value))
                {
                    await newScriptBuilder.AddScriptBootlegger(ruleModal.Value);
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                }
                return;
            }
            if (bootleggerId.StartsWith("Edit") && int.TryParse(bootleggerId["Edit".Length..], out int index) && args.Values.TryGetValue("deBOTCEditScriptModalBootleggerRemoveRule", out CheckboxModalSubmission removeCheckbox))
            {
                if (removeCheckbox.Value)
                {
                    await newScriptBuilder.RemoveScriptBootlegger(index);
                }
                else if (args.Values.TryGetValue("deBOTCEditScriptModalBootleggerEditRule", out TextInputModalSubmission editedRule) && !string.IsNullOrWhiteSpace(editedRule.Value))
                {
                    scriptData.SetBootleggerRule(index, editedRule.Value);
                    await newScriptBuilder.SetScriptBootlegger(index, editedRule.Value);
                }
                else
                {
                    return;
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
            }
            return;
        }
        if (id.StartsWith("Order"))
        {
            bool first = newScriptBuilder.Current.Type == PageType.FirstNight;
            string orderId = id["Order".Length..];
            if (orderId == "Edit")
            {
                if (!args.Values.TryGetValue("deBOTCEditScriptModalOrderEditValue", out TextInputModalSubmission entryModal) || string.IsNullOrWhiteSpace(entryModal.Value))
                {
                    return;
                }
                string[] newOrderRaw = entryModal.Value.Split('\n');
                string[] allIds = newScriptBuilder.Script.AllIds;
                List<string> newOrder = [];
                for (int i = 0; i < newOrderRaw.Length; i++)
                {
                    string entry = newOrderRaw[i].Replace(" ", string.Empty).Trim().ToLower();
                    if (!entry.IsValidNightOrderEntry(first, allIds))
                    {
                        continue;
                    }
                    newOrder.Add(entry);
                }
                bool update = true;
                string[] current;
                if (first)
                {
                    current = scriptData.FirstNight ?? await newScriptBuilder.Script.GetDefaultNightOrder(true);
                }
                else
                {
                    current = scriptData.OtherNight ?? await newScriptBuilder.Script.GetDefaultNightOrder(false);
                }
                if (newOrder.Count == current.Length)
                {
                    update = false;
                    for (int i = 0; i < newOrder.Count; i++)
                    {
                        if (newOrder[i] != current[i])
                        {
                            update = true;
                            break;
                        }
                    }
                }
                if (!update)
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("No changes were made!").AsEphemeral());
                    return;
                }
                if (first)
                {
                    await newScriptBuilder.SetScriptFirstNight([..newOrder]);
                }
                else
                {
                    await newScriptBuilder.SetScriptOtherNight([..newOrder]);
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                return;
            }
            if (orderId == "Manipulate")
            {
                if (!args.Values.TryGetValue("deBOTCEditScriptModalOrderManipulateOption", out RadioGroupModalSubmission radioModal))
                {
                    return;
                }
                string[] allIds = newScriptBuilder.Script.AllIds;
                bool update = false;
                switch (radioModal.Value)
                {
                    case "Set":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditScriptModalOrderEntry", out TextInputModalSubmission entryModal) || !args.Values.TryGetValue("deBOTCEditScriptModalOrderIndex", out TextInputModalSubmission indexModal) || !int.TryParse(indexModal.Value, out int index))
                        {
                            break;
                        }
                        string entry = entryModal.Value.Replace(" ", string.Empty).Trim().ToLower();
                        if (entry.ContainsAnyWhiteSpace() || !entry.IsValidNightOrderEntry(first, allIds))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Script.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.SetScriptFirstNightEntry(index, entry);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Script.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.SetScriptOtherNightEntry(index, entry);
                        break;
                    }
                    case "Append":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditScriptModalOrderEntry", out TextInputModalSubmission entryModal))
                        {
                            break;
                        }
                        string entry = entryModal.Value.Replace(" ", string.Empty).Trim().ToLower();
                        if (entry.ContainsAnyWhiteSpace() || !entry.IsValidNightOrderEntry(first, allIds))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Script.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.AddScriptFirstNightEntry(entry);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Script.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.AddScriptOtherNightEntry(entry);
                        break;
                    }
                    case "Insert":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditScriptModalOrderEntry", out TextInputModalSubmission entryModal) || !args.Values.TryGetValue("deBOTCEditScriptModalOrderIndex", out TextInputModalSubmission indexModal) || !int.TryParse(indexModal.Value, out int index))
                        {
                            break;
                        }
                        string entry = entryModal.Value.Replace(" ", string.Empty).Trim().ToLower();
                        if (entry.ContainsAnyWhiteSpace() || !entry.IsValidNightOrderEntry(first, allIds))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Script.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.SetScriptFirstNightEntry(index, entry, true);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Script.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.SetScriptOtherNightEntry(index, entry, true);
                        break;
                    }
                    case "Remove":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditScriptModalOrderIndex", out TextInputModalSubmission indexModal) || !int.TryParse(indexModal.Value, out int index))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Script.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.RemoveScriptFirstNightEntry(index);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Script.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.RemoveScriptOtherNightEntry(index);
                        break;
                    }
                }
                if (update)
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                    return;
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("No changes were made!").AsEphemeral());
                return;
            }
            return;
        }
        if (id.StartsWith("Change"))
        {
            string changeId = id["Change".Length..];
            string noChangeReason = "Something went wrong with the modal!";
            bool update = false;
            if (args.Values.TryGetValue($"deBOTCEditScriptModalChange{changeId}Value", out TextInputModalSubmission value))
            {
                switch (changeId)
                {
                    case "Name":
                    {
                        if (scriptData.Name == value.Value)
                        {
                            noChangeReason = "Script name remained the same!";
                            break;
                        }
                        if (await DataStorage.CustomScriptExists(value.Value, info.GuildId, scriptData.Author))
                        {
                            noChangeReason = "A script of this combination of name and author already exists!";
                            break;
                        }
                        await newScriptBuilder.SetScriptName(value.Value);
                        update = true;
                        break;
                    }
                    case "Author":
                    {
                        if (scriptData.Author == value.Value)
                        {
                            noChangeReason = "Script author remained the same!";
                            break;
                        }
                        if (await DataStorage.CustomScriptExists(scriptData.Name, info.GuildId, value.Value))
                        {
                            noChangeReason = "A script of this combination of name and author already exists!";
                            break;
                        }
                        await newScriptBuilder.SetScriptAuthor(value.Value);
                        update = true;
                        break;
                    }
                    case "Logo":
                    {
                        Uri newLogo = DeBUtils.UriCreate(value.Value);
                        if (newLogo == null)
                        {
                            noChangeReason = $"Logo link was invalid! ({value.Value})";
                            break;
                        }
                        await newScriptBuilder.SetScriptLogo(newLogo);
                        update = true;
                        break;
                    }
                    case "Background":
                    {
                        Uri newBackground = DeBUtils.UriCreate(value.Value);
                        if (newBackground == null)
                        {
                            noChangeReason = $"Background link was invalid! ({value.Value})";
                            break;
                        }
                        await newScriptBuilder.SetScriptBackground(newBackground);
                        update = true;
                        break;
                    }
                    case "Almanac":
                    {
                        Uri newAlmanac = DeBUtils.UriCreate(value.Value);
                        if (newAlmanac == null)
                        {
                            noChangeReason = $"Almanac link was invalid! ({value.Value})";
                            break;
                        }
                        await newScriptBuilder.SetScriptAlmanac(newAlmanac);
                        update = true;
                        break;
                    }
                    default:
                        break;
                }
            }
            if (!update)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"No change was made! {noChangeReason}").AsEphemeral());
                return;
            }
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
            return;
        }
    }
    private void NewPage(PageInfo newPage)
    {
        int lastPage = PageIndex - 1;
        if (HasBack && BackPages[lastPage] == newPage)
        {
            PageIndex = lastPage;
            return;
        }
        bool notLast = HasForward;
        PageIndex++;
        if (notLast)
        {
            if (BackPages[PageIndex] == newPage)
            {
                return;
            }
            BackPages.RemoveRange(PageIndex, BackPages.Count - PageIndex);
        }
        BackPages.Add(newPage);
    }
    internal static DiscordModalBuilder CreateInitialModal()
    {
        return new DiscordModalBuilder().WithTitle("Add New Script").WithCustomId("deBOTCEditScriptModalNew").AddTextInput(new DiscordTextInputComponent("deBOTCEditScriptModalNewName", "name me...", required: false, max_length: 50), "Script Name", "If you wish to create a script from scratch, enter your desired name here. It can be changed later.").AddTextInput(new("deBOTCEditScriptModalNewAuthor", "author me...", required: false, max_length: 50), "Script Author", "If you wish to create a script from scratch, enter the author here. It can be changed later.").AddCheckbox(new("deBOTCEditScriptModalNewNickname"), "Use Discord Nickname", "Selecting this will set the author to whatever your Discord nickname is in this server").AddFileUpload(new DiscordFileUploadComponent("deBOTCEditScriptModalNewFile", 0, 1, false), "Script Json", "Add a new script by uploading a complete script .json file");
    }
    private static DiscordModalBuilder CreateChangeModal(string type, CustomScriptData scriptData)
    {
        string value = null;
        int? max = null;
        string desc = null;
        switch (type)
        {
            case "Name":
            {
                value = scriptData.Name;
                max = 50;
                desc = "Enter the name of this script.";
                break;
            }
            case "Author":
            {
                value = scriptData.Author;
                max = 50;
                desc = "Enter the author of this script.";
                break;
            }
            case "Logo":
            {
                value = scriptData.Logo?.ToString();
                max = 250;
                desc = "Enter an image link. If the link syntax is incorrect, the logo will remain unchanged.";
                break;
            }
            case "Background":
            {
                value = scriptData.Background?.ToString();
                max = 250;
                desc = "Enter an image link. If the link syntax is incorrect, the background will remain unchanged.";
                break;
            }
            case "Almanac":
            {
                value = scriptData.Almanac?.ToString();
                max = 250;
                desc = "Enter a webpage link. If the link syntax is incorrect, the almanac will remain unchanged.";
                break;
            }
        }
        return new DiscordModalBuilder().WithTitle($"Change Script {type}").WithCustomId($"deBOTCEditScriptModalChange{type}").AddTextInput(new($"deBOTCEditScriptModalChange{type}Value", value: value, max_length: max), $"New {type}", desc);
    }
    private static DiscordModalBuilder CreateBootleggerNewModal()
    {
        return new DiscordModalBuilder().WithTitle("Confirm").WithCustomId("deBOTCEditScriptModalBootleggerNew").AddCheckbox(new("deBOTCEditScriptModalBootleggerNewConfirm"), "Add a Bootlegger to the script?", "Checking this will add the \"Bootlegger\" Loric to the script.");
    }
    private static DiscordModalBuilder CreateBootleggerAddModal()
    {
        return new DiscordModalBuilder().WithTitle("New Bootlegger Rule").WithCustomId("deBOTCEditScriptModalBootleggerAdd").AddTextInput(new("deBOTCEditScriptModalBootleggerAddRule", style: DiscordTextInputStyle.Paragraph), "Rule to Add", "An additional Bootlegger rule to apply to the script.");
    }
    private static DiscordModalBuilder CreateBootleggerEditModal(int index, string original)
    {
        return new DiscordModalBuilder().WithTitle("Edit or Remove Bootlegger Rule").WithCustomId("deBOTCEditScriptModalBootleggerEdit" + index).AddTextInput(new("deBOTCEditScriptModalBootleggerEditRule", value: original, required: false, style: DiscordTextInputStyle.Paragraph), "New Rule " + (index + 1) + " Text", "The new text representing Bootlegger rule " + (index + 1) + " for this script.").AddCheckbox(new("deBOTCEditScriptModalBootleggerRemoveRule"), "Remove this rule?", "Checking this will ignore the new rule and simply remove this entry.");
    }
    private static DiscordModalBuilder CreateOrderEditModal(bool first, string[] order)
    {
        string titleString;
        string descString = "Entries are character IDs, \"dusk\"";
        if (first)
        {
            titleString = "First Night Order";
            descString += " or \"dawn\".";
        }
        else
        {
            titleString = "Other Night Order";
            descString += ", \"dawn\", \"minioninfo\" or \"demoninfo\".";
        }
        return new DiscordModalBuilder().WithTitle("New " + titleString).WithCustomId("deBOTCEditScriptModalOrderEdit").AddTextDisplay(descString).AddTextInput(new("deBOTCEditScriptModalOrderEditValue", value: string.Join('\n', order), style: DiscordTextInputStyle.Paragraph), "Complete " + titleString, "Set the whole " + titleString + ", separating entries by new-line.");
    }
    private static DiscordModalBuilder CreateOrderModal(bool first)
    {
        string titleString = "Manipulate ";
        string descString = "Entries are character IDs, \"dusk\"";
        if (first)
        {
            titleString += " a First Night Order Entry";
            descString += ", \"dawn\", \"minioninfo\" or \"demoninfo\".";
        }
        else
        {
            titleString = " an Other Night Order Entry";
            descString += " or \"dawn\".";
        }
        return new DiscordModalBuilder().WithTitle(titleString).WithCustomId("deBOTCEditScriptModalOrderManipulate").AddTextDisplay(descString).AddRadioGroup(new("deBOTCEditScriptModalOrderManipulateOption", [new("Set", "Set", "Set the entry at the specified index to a new value.", true), new("Append", "Append", "Add the entry to the end of the night order. Index is ignored."), new("Insert", "Insert", "Insert the entry into the order at the specified index, shifting the other entries down."), new("Remove", "Remove", "Remove the entry at the specified index. Input entry is ignored.")], true), "Select One").AddTextInput(new("deBOTCEditScriptModalOrderEntry", required: false), "New Entry", "An entry to add to the night order.").AddTextInput(new("deBOTCEditScriptModalOrderIndex", required: false, max_length: 3), "Night Order Index", "The zero-based index target. Must be an positive integer.");
    }
    private async Task<DiscordInteractionResponseBuilder> GetUpdatedResponse()
    {
        return new DiscordInteractionResponseBuilder(await GetUpdatedMessage()).AsEphemeral();
    }
    private async Task<DiscordMessageBuilder> GetUpdatedMessage()
    {
        return await PageInfo.CreateInfoMessage(this);
    }
    private async Task SetScriptName(string newName)
    {
        string oldName = Script.CustomScript.Name;
        string oldCacheId = DeBUtils.ScriptCacheId(ServerId, oldName, Script.CustomScript.Author);
        DeBOTCBot.Cache.Remove(oldCacheId);
        Script.CustomScript.Name = newName;
        DeBOTCBot.Cache.Set(DeBUtils.ScriptCacheId(ServerId, Script.CustomScript.Name, Script.CustomScript.Author), Script);
        await DataStorage.SetCustomScriptName(ServerId, Script.CustomScript.Name, oldName, Script.CustomScript.Author);
    }
    private async Task SetScriptAuthor(string newAuthor)
    {
        string oldAuthor = Script.CustomScript.Author;
        string oldCacheId = DeBUtils.ScriptCacheId(ServerId, Script.CustomScript.Name, oldAuthor);
        DeBOTCBot.Cache.Remove(oldCacheId);
        Script.CustomScript.Author = newAuthor;
        DeBOTCBot.Cache.Set(DeBUtils.ScriptCacheId(ServerId, Script.CustomScript.Name, Script.CustomScript.Author), Script);
        await DataStorage.SetCustomScriptAuthor(ServerId, Script.CustomScript.Author, Script.CustomScript.Name, oldAuthor);
    }
    private async Task SetScriptHideTitle(bool newHideTitle)
    {
        Script.CustomScript.HideTitle = newHideTitle;
        await DataStorage.SetCustomScriptHideTitle(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.HideTitle);
    }
    private async Task SetScriptLogo(Uri newLogo)
    {
        Script.CustomScript.Logo = newLogo;
        await DataStorage.SetCustomScriptLogo(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.Logo);
    }
    private async Task SetScriptBackground(Uri newBackground)
    {
        Script.CustomScript.Background = newBackground;
        await DataStorage.SetCustomScriptBackground(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.Background);
    }
    private async Task SetScriptAlmanac(Uri newAlmanac)
    {
        Script.CustomScript.Almanac = newAlmanac;
        await DataStorage.SetCustomScriptAlmanac(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.Almanac);
    }
    private async Task<bool> AddScriptBootlegger(string newBootlegger)
    {
        if (!Script.CustomScript.AddBootleggerRule(newBootlegger))
        {
            return false;
        }
        return await DataStorage.AddCustomScriptBootlegger(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.Bootlegger.Last());
    }
    private async Task<bool> RemoveScriptBootlegger(int bootleggerIndex)
    {
        if (bootleggerIndex < 0 || bootleggerIndex >= Script.CustomScript.Bootlegger.Length)
        {
            return false;
        }
        string oldBootlegger = Script.CustomScript.Bootlegger[bootleggerIndex];
        if (!Script.CustomScript.RemoveBootleggerRule(bootleggerIndex))
        {
            return false;
        }
        return await DataStorage.RemoveCustomScriptBootlegger(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, oldBootlegger);
    }
    private async Task<bool> SetScriptBootlegger(int bootleggerIndex, string newBootlegger, bool shift = false)
    {
        if (bootleggerIndex < 0 || bootleggerIndex >= Script.CustomScript.Bootlegger.Length)
        {
            return false;
        }
        if (!Script.CustomScript.SetBootleggerRule(bootleggerIndex, newBootlegger, shift))
        {
            return false;
        }
        return await DataStorage.SetCustomScriptBootlegger(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.Bootlegger);
    }
    private async Task SetScriptBootlegger(string[] newBootlegger)
    {
        Script.CustomScript.Bootlegger = newBootlegger;
        await DataStorage.SetCustomScriptBootlegger(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.Bootlegger);
    }
    private async Task<bool> AddScriptFirstNightEntry(string newEntry)
    {
        if (!Script.CustomScript.AddFirstNightEntry(newEntry))
        {
            return false;
        }
        return await DataStorage.AddCustomScriptFirstNightEntry(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.FirstNight.Last());
    }
    private async Task<bool> RemoveScriptFirstNightEntry(int entryIndex)
    {
        if (entryIndex < 0 || entryIndex >= Script.CustomScript.FirstNight.Length)
        {
            return false;
        }
        string oldEntry = Script.CustomScript.FirstNight[entryIndex];
        if (!Script.CustomScript.RemoveFirstNightEntry(entryIndex))
        {
            return false;
        }
        return await DataStorage.RemoveCustomScriptFirstNightEntry(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, oldEntry);
    }
    private async Task<bool> SetScriptFirstNightEntry(int entryIndex, string newEntry, bool shift = false)
    {
        if (entryIndex < 0 || entryIndex >= Script.CustomScript.FirstNight.Length)
        {
            return false;
        }
        if (!Script.CustomScript.SetFirstNightEntry(entryIndex, newEntry, shift))
        {
            return false;
        }
        return await DataStorage.SetCustomScriptFirstNight(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.FirstNight);
    }
    private async Task SetScriptFirstNight(string[] newFirstNight)
    {
        Script.CustomScript.FirstNight = newFirstNight;
        await DataStorage.SetCustomScriptFirstNight(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.FirstNight);
    }
    private async Task<bool> AddScriptOtherNightEntry(string newEntry)
    {
        if (!Script.CustomScript.AddOtherNightEntry(newEntry))
        {
            return false;
        }
        return await DataStorage.AddCustomScriptOtherNightEntry(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.OtherNight.Last());
    }
    private async Task<bool> RemoveScriptOtherNightEntry(int entryIndex)
    {
        if (entryIndex < 0 || entryIndex >= Script.CustomScript.OtherNight.Length)
        {
            return false;
        }
        string oldEntry = Script.CustomScript.OtherNight[entryIndex];
        if (!Script.CustomScript.RemoveOtherNightEntry(entryIndex))
        {
            return false;
        }
        return await DataStorage.RemoveCustomScriptOtherNightEntry(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, oldEntry);
    }
    private async Task<bool> SetScriptOtherNightEntry(int entryIndex, string newEntry, bool shift = false)
    {
        if (entryIndex < 0 || entryIndex >= Script.CustomScript.OtherNight.Length)
        {
            return false;
        }
        if (!Script.CustomScript.SetOtherNightEntry(entryIndex, newEntry, shift))
        {
            return false;
        }
        return await DataStorage.SetCustomScriptOtherNight(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.OtherNight);
    }
    private async Task SetScriptOtherNight(string[] newOtherNight)
    {
        Script.CustomScript.OtherNight = newOtherNight;
        await DataStorage.SetCustomScriptOtherNight(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, Script.CustomScript.OtherNight);
    }
    internal async Task<bool> AddScriptCharacter(string characterId)
    {
        if (BOTCData.CharacterIds.Contains(characterId))
        {
            if (Script.VanillaCharacters.Contains(characterId))
            {
                return false;
            }
            Script.VanillaCharacters.Add(characterId);
        }
        else
        {
            Character newCharacter = await DataStorage.GetCustomCharacter(ServerId, characterId);
            if (newCharacter == null || Script.CustomCharacters.Contains(newCharacter))
            {
                return false;
            }
            Script.CustomCharacters.Add(newCharacter);
        }
        await DataStorage.AddCustomScriptCharacter(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, characterId);
        Script.UpdatedCharacters = true;
        return true;
    }
    internal async Task<bool> RemoveScriptCharacter(string characterId)
    {
        bool doUpdate;
        if (BOTCData.CharacterIds.Contains(characterId))
        {
            doUpdate = Script.VanillaCharacters.Remove(characterId);
        }
        else
        {
            doUpdate = Script.CustomCharacters.Remove(await DataStorage.GetCustomCharacter(ServerId, characterId));
        }
        if (!doUpdate)
        {
            return false;
        }
        await DataStorage.RemoveCustomScriptCharacter(ServerId, Script.CustomScript.Name, Script.CustomScript.Author, characterId);
        Script.UpdatedCharacters = true;
        return true;
    }
}
internal class EditCharacterBuilder(ulong serverId, Character character)
{
    internal enum PageType
    {
        Initial,
        None,
        Jinxes,
        Integrations
    }
    internal readonly struct PageInfo(PageType type = PageType.Initial, int page = 0)
    {
        internal PageType Type { get; } = type;
        internal int SubPage { get; } = page;
        internal PageInfo NewTypePage(PageType newPageType)
        {
            return newPageType == Type ? this : new(newPageType);
        }
        internal PageInfo NewSubPage(bool next)
        {
            return new(Type, next ? SubPage + 1 : SubPage - 1);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(EditCharacterBuilder builder)
        {
            return await builder.Current.CreateInfoMessage(builder.Character, builder.HasForward, builder.HasBack);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(Character character, bool hasForward = false, bool hasBack = false)
        {
            return await CreateInfoMessage(Type, character, hasForward, hasBack, SubPage);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(PageType type, Character character, bool hasForward = false, bool hasBack = false, int subPage = 0)
        {
            switch (type)
            {
                case PageType.Jinxes:
                {
                    return CreateEditCharacterJinxesMessage(character, hasForward, hasBack, subPage);
                }
                case PageType.Integrations:
                {
                    return CreateEditCharacterIntegrationsMessage(character, hasForward, hasBack, subPage);
                }
                default:
                {
                    return CreateEditCharacterMessage(character, hasForward, hasBack);
                }
            }
        }
        private static DiscordMessageBuilder CreateEditCharacterMessage(Character character, bool hasForward, bool hasBack)
        {
            List<DiscordComponent> components = [];
            List<string> selectOptions = [];
            StringBuilder newString = new();
            if (serverId.HasValue)
            {
                newString.Append('\t').Append(DeBUtils.ScriptCacheId(serverId.Value, scriptData.Name, scriptData.Author));
            }
            string cacheId = newString.ToString();
            components.Add(new DiscordSectionComponent(newString.Clear().Append("## Name\n").Append(Formatter.Sanitize(scriptData.Name)).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditName" + cacheId, "Edit")));
            if (string.IsNullOrEmpty(scriptData.Author))
            {
                selectOptions.Add("Author");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Author").Append(Formatter.Sanitize(scriptData.Author)).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditAuthor" + cacheId, "Edit")));
            }
            if (scriptData.Logo == null)
            {
                selectOptions.Add("Logo");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Logo").Append(Formatter.Sanitize(scriptData.Logo.ToString())).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditLogo" + cacheId, "Edit")));
            }
            components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Hide Title").Append(scriptData.HideTitle).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditHideTitle" + cacheId, "Edit")));
            if (scriptData.Background == null)
            {
                selectOptions.Add("Background");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Background").Append(Formatter.Sanitize(scriptData.Background.ToString())).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditBackground" + cacheId, "Edit")));
            }
            if (scriptData.Almanac == null)
            {
                selectOptions.Add("Almanac");
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().AppendLine("## Almanac").Append(Formatter.Sanitize(scriptData.Almanac.ToString())).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditAlmanac" + cacheId, "Edit")));
            }
            List<DiscordButtonComponent> buttons = [new(DiscordButtonStyle.Secondary, "deBOTCEditCharacterBack", string.Empty, !hasBack, new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCEditCharacterForward", string.Empty, !hasForward, new("⏩"))];
            if (scriptData.Bootlegger != null)
            {
                newString.Clear().Append("## Bootlegger Rule");
                if (scriptData.Bootlegger.Length > 1)
                {
                    newString.Append("s\n- ").AppendJoin("\n- ", scriptData.Bootlegger);
                }
                else
                {
                    newString.Append("\n- ").Append(scriptData.Bootlegger[0]);
                }
                components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditBootlegger" + cacheId, "Edit")));
            }
            else if (hasBootlegger)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditCharacterEditBootlegger" + cacheId, "Bootlegger"));
            }
            else
            {
                selectOptions.Add("Bootlegger");
            }
            if (scriptData.FirstNight == null)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditCharacterEditFirstNight" + cacheId, "First Night Order"));
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().Append("## Custom First Night Order\n- ").AppendJoin("\n- ", scriptData.FirstNight).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditFirstNight" + cacheId, "Edit")));
            }
            if (scriptData.OtherNight == null)
            {
                buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCEditCharacterEditOtherNight" + cacheId, "Other Night Order"));
            }
            else
            {
                components.Add(new DiscordSectionComponent(newString.Clear().Append("## Custom Other Night Order\n- ").AppendJoin("\n- ", scriptData.OtherNight).ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditOtherNight" + cacheId, "Edit")));
            }
            newString.Clear().Append("## ");
            if (characters.Count == 0)
            {
                newString.Append("No Characters!");
            }
            else
            {
                int totalIndex = newString.Length;
                int totalCharacters = 0;
                newString.AppendLine(" Characters");
                for (Team i = Team.Townsfolk; i <= Team.Loric; i++)
                {
                    if (characters.TryGetValue(i, out List<Character> teamList))
                    {
                        totalCharacters += teamList.Count;
                        newString.Append("\n**").Append(teamList.Count).Append(' ').Append(i);
                        if (i > Team.Townsfolk && i < Team.Fabled)
                        {
                            newString.Append('s');
                        }
                        newString.Append("**\n- ").AppendJoin("\n- ", teamList.Select(x => x.Name));
                        continue;
                    }
                }
                newString.Insert(totalIndex, totalCharacters);
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCEditCharacterEditCharacters" + cacheId, "Edit")));
            if (selectOptions.Count > 0)
            {
                DiscordSelectComponentOption[] selectOptionComponents = new DiscordSelectComponentOption[selectOptions.Count];
                for (int i = 0; i < selectOptions.Count; i++)
                {
                    string option = selectOptions[i];
                    selectOptionComponents[i] = new(option, option, newString.Clear().Append("Add a new ").Append(option).Append(" to the script").ToString());
                }
                components.Add(new DiscordActionRowComponent([new DiscordSelectComponent("deBOTCEditCharacterAdd" + cacheId, "Options to Add", selectOptionComponents)]));
            }
            components.Add(new DiscordActionRowComponent(buttons));
            return new DiscordMessageBuilder().EnableV2Components().AddContainerComponent(new(components, color: DeBUtils.Script));
        }
        public override readonly bool Equals(object obj)
        {
            return obj is PageInfo page && Type == page.Type && SubPage == page.SubPage;
        }
        public static bool operator ==(PageInfo left, PageInfo right)
        {
            return left.Equals(right);
        }
        public static bool operator !=(PageInfo left, PageInfo right)
        {
            return !left.Equals(right);
        }
        public override readonly int GetHashCode()
        {
            return Type.GetHashCode() + SubPage.GetHashCode();
        }
    }
    internal ulong ServerId { get; } = serverId;
    internal Character Character { get; } = character ?? new Character(preId: "newcharacter", "New Character", Team.Townsfolk, "No ability.");
    private List<PageInfo> BackPages { get; } = [new()];
    private int PageIndex { get; set; } = 0;
    internal PageInfo Current => BackPages[PageIndex];
    private bool HasForward => PageIndex < BackPages.Count - 1;
    private bool HasBack => BackPages.Count > 0 && PageIndex > 0;
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        if (!DeBOTCBot.Cache.TryGetValue(args.Message.Id, out EditCharacterBuilder newScriptBuilder))
        {
            string[] parts = id.Split('\t');
            if (parts.Length < 3)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This script builder may have timed out!").AsEphemeral());
                return false;
            }
            string oldCacheId = '\t' + string.Join('\t', parts[1..]);
            if (!DeBOTCBot.Cache.TryGetValue(oldCacheId, out newScriptBuilder))
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This script builder may have timed out!").AsEphemeral());
                return false;
            }
            DeBOTCBot.Cache.Remove(oldCacheId);
            DeBOTCBot.Cache.Set(args.Message.Id, newScriptBuilder);
            newScriptBuilder.BackPages.Clear();
            newScriptBuilder.BackPages.Add(new(PageType.None));
            id = parts[0];
        }
        ServerInfo info = DeBOTCBot.Servers[args.Guild.Id];
        bool modal = false;
        bool update = false;
        PageInfo page = newScriptBuilder.Current;
        switch (id)
        {
            case "Add":
            {
                string value = args.Values.FirstOrDefault();
                if (string.IsNullOrWhiteSpace(value))
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                    break;
                }
                if (value == "Bootlegger")
                {
                    if (newScriptBuilder.Character.VanillaCharacters.Contains("bootlegger"))
                    {
                        newScriptBuilder.NewPage(page.NewTypePage(PageType.Bootlegger));
                        update = true;
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerNewModal());
                    modal = true;
                    break;
                }
                break;
            }
            case "Back":
            {
                if (newScriptBuilder.BackPages[newScriptBuilder.PageIndex - 1].Type == PageType.Bootlegger && !(newScriptBuilder.Character.VanillaCharacters?.Contains("bootlegger") ?? false))
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerNewModal());
                    modal = true;
                    break;
                }
                newScriptBuilder.PageIndex--;
                update = true;
                break;
            }
            case "Forward":
            {
                if (newScriptBuilder.BackPages[newScriptBuilder.PageIndex + 1].Type == PageType.Bootlegger && !(newScriptBuilder.Character.VanillaCharacters?.Contains("bootlegger") ?? false))
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerNewModal());
                    modal = true;
                    break;
                }
                newScriptBuilder.PageIndex++;
                update = true;
                break;
            }
            case "PageBack":
            {
                newScriptBuilder.NewPage(page.NewSubPage(false));
                update = true;
                break;
            }
            case "PageNext":
            {
                newScriptBuilder.NewPage(page.NewSubPage(true));
                update = true;
                break;
            }
            default:
            {
                if (id.StartsWith("Character"))
                {
                    string characterId = id["Character".Length..];
                    if (characterId == "Edit")
                    {
                        CharacterBrowserBuilder browser = new(info.GuildId, args.Message.Id);
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterBrowserBuilder.PageInfo.CreateInfoMessage(browser)).AsEphemeral());
                        DeBOTCBot.Cache.Set((await args.Interaction.GetOriginalResponseAsync()).Id, browser);
                        break;
                    }
                    Character character = await DataStorage.GetAnyCharacter(characterId, args.Guild.Id);
                    if (character == null)
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Character \"{characterId}\" could not be found!").AsEphemeral());
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterInfoBuilder.InitialMessage(character, true)).AsEphemeral());
                    DiscordMessage characterMessage = await args.Interaction.GetOriginalResponseAsync();
                    await info.AddCharacterInfoBuilder(characterMessage.Id, new(characterMessage, character), true);
                    break;
                }
                if (id.StartsWith("Edit"))
                {
                    string editId = id["Edit".Length..];
                    switch (editId)
                    {
                        case "Characters":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.Characters));
                            update = true;
                            break;
                        }
                        case "Bootlegger":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.Bootlegger));
                            update = true;
                            break;
                        }
                        case "FirstNight":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.FirstNight));
                            update = true;
                            break;
                        }
                        case "OtherNight":
                        {
                            newScriptBuilder.NewPage(page.NewTypePage(PageType.OtherNight));
                            update = true;
                            break;
                        }
                        case "HideTitle":
                        {
                            await newScriptBuilder.SetScriptHideTitle(!newScriptBuilder.Character.CustomScript.HideTitle);
                            update = true;
                            break;
                        }
                        default:
                        {
                            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateChangeModal(editId, newScriptBuilder.Character.CustomScript));
                            modal = true;
                            break;
                        }
                    }
                    break;
                }
                if (id.StartsWith("Bootlegger"))
                {
                    string bootleggerId = id["Bootlegger".Length..];
                    if (bootleggerId == "Add")
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerAddModal());
                        modal = true;
                        break;
                    }
                    if (bootleggerId == "Remove")
                    {
                        await newScriptBuilder.SetScriptBootlegger(null);
                        await newScriptBuilder.RemoveScriptCharacter("bootlegger");
                        newScriptBuilder.NewPage(page.NewTypePage(PageType.None));
                        update = true;
                        break;
                    }
                    if (!bootleggerId.StartsWith("Edit") || !int.TryParse(bootleggerId["Edit".Length..], out int index))
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateBootleggerEditModal(index, newScriptBuilder.Character.CustomScript.Bootlegger[index]));
                    modal = true;
                    break;
                }
                if (id.StartsWith("Order"))
                {
                    string orderId = id["Order".Length..];
                    if (orderId == "Edit")
                    {
                        bool first = page.Type == PageType.FirstNight;
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateOrderEditModal(first, await newScriptBuilder.Character.GetDefaultNightOrder(first)));
                        modal = true;
                        break;
                    }
                    if (orderId == "Manipulate")
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, CreateOrderModal(page.Type == PageType.FirstNight));
                        modal = true;
                        break;
                    }
                    if (orderId != "Reset")
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                        break;
                    }
                    if (page.Type == PageType.FirstNight)
                    {
                        await newScriptBuilder.SetScriptFirstNight(null);
                    }
                    else if (page.Type == PageType.OtherNight)
                    {
                        await newScriptBuilder.SetScriptOtherNight(null);
                    }
                    else
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Something went wrong!").AsEphemeral());
                        break;
                    }
                    update = true;
                    break;
                }
                throw new ArgumentException("Button ID was invalid!", id);
            }
        }
        if (!update)
        {
            return modal;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
        return false;
    }
    internal static async Task Modal(ModalSubmittedEventArgs args, string id)
    {
        ServerInfo info = DeBOTCBot.Servers[args.Interaction.GuildId.Value];
        if (id == "New")
        {
            string failReason = null;
            string name = null;
            if (args.Values.TryGetValue("deBOTCEditCharacterModalNewName", out TextInputModalSubmission modalName))
            {
                name = modalName.Value;
            }
            if (!string.IsNullOrWhiteSpace(name))
            {
                string author = null;
                if (args.Values.TryGetValue("deBOTCEditCharacterModalNewAuthor", out TextInputModalSubmission modalAuthor))
                {
                    author = modalAuthor.Value;
                }
                else if (args.Values.TryGetValue("deBOTCEditCharacterModalNewNickname", out CheckboxModalSubmission modalNickname) && modalNickname.Value)
                {
                    author = (await args.Interaction.Guild.GetMemberAsync(args.Interaction.User.Id))?.Nickname;
                }
                if (await DataStorage.AnyScriptExists(name, info.GuildId, author))
                {
                    failReason = "A script with this combination of name and author already exists!";
                }
                else
                {
                    CustomScriptData newScriptData = new(name, author);
                    ScriptFull newScript = new(newScriptData, null);
                    if (await DataStorage.SetCustomScriptData(info.GuildId, newScriptData.Name, newScriptData.Author))
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await PageInfo.CreateInfoMessage(PageType.Initial, newScriptData, false, await newScript.GetAllCharacters(), info.GuildId)).AsEphemeral());
                        DeBOTCBot.Cache.Set('\t' + DeBUtils.ScriptCacheId(info.GuildId, newScriptData.Name, newScriptData.Author), new EditCharacterBuilder(info.GuildId, newScript), DeBUtils.EphemeralOptions);
                        return;
                    }
                    else
                    {
                        failReason = "Something went wrong while uploading the script to the database!";
                    }
                }
            }
            if (failReason != null)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Failed to add new script! {failReason}").AsEphemeral());
                return;
            }
            DiscordAttachment attachment = null;
            if (args.Values.TryGetValue("deBOTCEditCharacterModalNewFile", out FileUploadModalSubmission modalFile))
            {
                attachment = modalFile.UploadedFiles.SingleOrDefault();
            }
            if (attachment?.Url == null)
            {
                failReason = "Attached file was not found!";
            }
            else
            {
                using HttpResponseMessage httpResponse = await DeBOTCBot.ContentHTTP.HTTPResponse(attachment.Url, true);
                if (httpResponse.IsSuccessStatusCode)
                {
                    Stream file = await httpResponse.Content.ReadAsStreamAsync();
                    ScriptFull script = null;
                    try
                    {
                        script = await BOTCData.GetScriptJson(file);
                    }
                    catch (Exception exception)
                    {
                        if (exception is JsonException jsonException)
                        {
                            failReason = jsonException.Message;
                        }
                        else
                        {
                            info.Logger.LogError(exception, "Failed to read script JSON!");
                        }
                    }
                    if (script != null)
                    {
                        CustomScriptData newScriptData = script.CustomScript;
                        if (await DataStorage.CustomScriptExists(newScriptData.Name, info.GuildId, newScriptData.Author) || await DataStorage.SetCustomScriptData(info.GuildId, script))
                        {
                            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await PageInfo.CreateInfoMessage(PageType.Initial, newScriptData, script.VanillaCharacters?.Contains("bootlegger") ?? false, await script.GetAllCharacters(), info.GuildId)).AsEphemeral());
                            DeBOTCBot.Cache.Set('\t' + DeBUtils.ScriptCacheId(info.GuildId, newScriptData.Name, newScriptData.Author), new EditCharacterBuilder(info.GuildId, script), DeBUtils.EphemeralOptions);
                            return;
                        }
                        else
                        {
                            failReason = "Something went wrong while uploading the script to the database!";
                        }
                    }
                }
                else
                {
                    failReason = "Attached file was not found!";
                }
            }
            if (failReason != null)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Failed to add new script! {failReason}").AsEphemeral());
            }
            return;
        }
        if (!DeBOTCBot.Cache.TryGetValue(args.Interaction.Message.Id, out EditCharacterBuilder newScriptBuilder))
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This script builder may have expired!").AsEphemeral());
            return;
        }
        CustomScriptData scriptData = newScriptBuilder.Character.CustomScript;
        if (id.StartsWith("Bootlegger"))
        {
            string bootleggerId = id["Bootlegger".Length..];
            if (bootleggerId == "New")
            {
                if (args.Values.TryGetValue("deBOTCEditCharacterModalBootleggerNewConfirm", out CheckboxModalSubmission confirmModal) && confirmModal.Value)
                {
                    await newScriptBuilder.AddScriptCharacter("bootlegger");
                    newScriptBuilder.NewPage(newScriptBuilder.Current.NewTypePage(PageType.Bootlegger));
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                }
                return;
            }
            if (bootleggerId == "Add")
            {
                if (args.Values.TryGetValue("deBOTCEditCharacterModalBootleggerAddRule", out TextInputModalSubmission ruleModal) && !string.IsNullOrWhiteSpace(ruleModal.Value))
                {
                    await newScriptBuilder.AddScriptBootlegger(ruleModal.Value);
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                }
                return;
            }
            if (bootleggerId.StartsWith("Edit") && int.TryParse(bootleggerId["Edit".Length..], out int index) && args.Values.TryGetValue("deBOTCEditCharacterModalBootleggerRemoveRule", out CheckboxModalSubmission removeCheckbox))
            {
                if (removeCheckbox.Value)
                {
                    await newScriptBuilder.RemoveScriptBootlegger(index);
                }
                else if (args.Values.TryGetValue("deBOTCEditCharacterModalBootleggerEditRule", out TextInputModalSubmission editedRule) && !string.IsNullOrWhiteSpace(editedRule.Value))
                {
                    scriptData.SetBootleggerRule(index, editedRule.Value);
                    await newScriptBuilder.SetScriptBootlegger(index, editedRule.Value);
                }
                else
                {
                    return;
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
            }
            return;
        }
        if (id.StartsWith("Order"))
        {
            bool first = newScriptBuilder.Current.Type == PageType.FirstNight;
            string orderId = id["Order".Length..];
            if (orderId == "Edit")
            {
                if (!args.Values.TryGetValue("deBOTCEditCharacterModalOrderEditValue", out TextInputModalSubmission entryModal) || string.IsNullOrWhiteSpace(entryModal.Value))
                {
                    return;
                }
                string[] newOrderRaw = entryModal.Value.Split('\n');
                string[] allIds = newScriptBuilder.Character.AllIds;
                List<string> newOrder = [];
                for (int i = 0; i < newOrderRaw.Length; i++)
                {
                    string entry = newOrderRaw[i].Replace(" ", string.Empty).Trim().ToLower();
                    if (!entry.IsValidNightOrderEntry(first, allIds))
                    {
                        continue;
                    }
                    newOrder.Add(entry);
                }
                bool update = true;
                string[] current;
                if (first)
                {
                    current = scriptData.FirstNight ?? await newScriptBuilder.Character.GetDefaultNightOrder(true);
                }
                else
                {
                    current = scriptData.OtherNight ?? await newScriptBuilder.Character.GetDefaultNightOrder(false);
                }
                if (newOrder.Count == current.Length)
                {
                    update = false;
                    for (int i = 0; i < newOrder.Count; i++)
                    {
                        if (newOrder[i] != current[i])
                        {
                            update = true;
                            break;
                        }
                    }
                }
                if (!update)
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("No changes were made!").AsEphemeral());
                    return;
                }
                if (first)
                {
                    await newScriptBuilder.SetScriptFirstNight([.. newOrder]);
                }
                else
                {
                    await newScriptBuilder.SetScriptOtherNight([.. newOrder]);
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                return;
            }
            if (orderId == "Manipulate")
            {
                if (!args.Values.TryGetValue("deBOTCEditCharacterModalOrderManipulateOption", out RadioGroupModalSubmission radioModal))
                {
                    return;
                }
                string[] allIds = newScriptBuilder.Character.AllIds;
                bool update = false;
                switch (radioModal.Value)
                {
                    case "Set":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditCharacterModalOrderEntry", out TextInputModalSubmission entryModal) || !args.Values.TryGetValue("deBOTCEditCharacterModalOrderIndex", out TextInputModalSubmission indexModal) || !int.TryParse(indexModal.Value, out int index))
                        {
                            break;
                        }
                        string entry = entryModal.Value.Replace(" ", string.Empty).Trim().ToLower();
                        if (entry.ContainsAnyWhiteSpace() || !entry.IsValidNightOrderEntry(first, allIds))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Character.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.SetScriptFirstNightEntry(index, entry);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Character.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.SetScriptOtherNightEntry(index, entry);
                        break;
                    }
                    case "Append":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditCharacterModalOrderEntry", out TextInputModalSubmission entryModal))
                        {
                            break;
                        }
                        string entry = entryModal.Value.Replace(" ", string.Empty).Trim().ToLower();
                        if (entry.ContainsAnyWhiteSpace() || !entry.IsValidNightOrderEntry(first, allIds))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Character.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.AddScriptFirstNightEntry(entry);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Character.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.AddScriptOtherNightEntry(entry);
                        break;
                    }
                    case "Insert":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditCharacterModalOrderEntry", out TextInputModalSubmission entryModal) || !args.Values.TryGetValue("deBOTCEditCharacterModalOrderIndex", out TextInputModalSubmission indexModal) || !int.TryParse(indexModal.Value, out int index))
                        {
                            break;
                        }
                        string entry = entryModal.Value.Replace(" ", string.Empty).Trim().ToLower();
                        if (entry.ContainsAnyWhiteSpace() || !entry.IsValidNightOrderEntry(first, allIds))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Character.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.SetScriptFirstNightEntry(index, entry, true);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Character.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.SetScriptOtherNightEntry(index, entry, true);
                        break;
                    }
                    case "Remove":
                    {
                        if (!args.Values.TryGetValue("deBOTCEditCharacterModalOrderIndex", out TextInputModalSubmission indexModal) || !int.TryParse(indexModal.Value, out int index))
                        {
                            break;
                        }
                        if (first)
                        {
                            if (scriptData.FirstNight == null)
                            {
                                await newScriptBuilder.SetScriptFirstNight(await newScriptBuilder.Character.GetDefaultNightOrder(true));
                            }
                            update = await newScriptBuilder.RemoveScriptFirstNightEntry(index);
                            break;
                        }
                        if (scriptData.OtherNight == null)
                        {
                            await newScriptBuilder.SetScriptOtherNight(await newScriptBuilder.Character.GetDefaultNightOrder(false));
                        }
                        update = await newScriptBuilder.RemoveScriptOtherNightEntry(index);
                        break;
                    }
                }
                if (update)
                {
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
                    return;
                }
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("No changes were made!").AsEphemeral());
                return;
            }
            return;
        }
        if (id.StartsWith("Change"))
        {
            string changeId = id["Change".Length..];
            string noChangeReason = "Something went wrong with the modal!";
            bool update = false;
            if (args.Values.TryGetValue($"deBOTCEditCharacterModalChange{changeId}Value", out TextInputModalSubmission value))
            {
                switch (changeId)
                {
                    case "Name":
                    {
                        if (scriptData.Name == value.Value)
                        {
                            noChangeReason = "Script name remained the same!";
                            break;
                        }
                        if (await DataStorage.CustomScriptExists(value.Value, info.GuildId, scriptData.Author))
                        {
                            noChangeReason = "A script of this combination of name and author already exists!";
                            break;
                        }
                        await newScriptBuilder.SetCharacterName(value.Value);
                        update = true;
                        break;
                    }
                    case "Author":
                    {
                        if (scriptData.Author == value.Value)
                        {
                            noChangeReason = "Script author remained the same!";
                            break;
                        }
                        if (await DataStorage.CustomScriptExists(scriptData.Name, info.GuildId, value.Value))
                        {
                            noChangeReason = "A script of this combination of name and author already exists!";
                            break;
                        }
                        await newScriptBuilder.SetCharacterTeam(value.Value);
                        update = true;
                        break;
                    }
                    case "Logo":
                    {
                        Uri newLogo = DeBUtils.UriCreate(value.Value);
                        if (newLogo == null)
                        {
                            noChangeReason = $"Logo link was invalid! ({value.Value})";
                            break;
                        }
                        await newScriptBuilder.SetScriptLogo(newLogo);
                        update = true;
                        break;
                    }
                    case "Background":
                    {
                        Uri newBackground = DeBUtils.UriCreate(value.Value);
                        if (newBackground == null)
                        {
                            noChangeReason = $"Background link was invalid! ({value.Value})";
                            break;
                        }
                        await newScriptBuilder.SetScriptBackground(newBackground);
                        update = true;
                        break;
                    }
                    case "Almanac":
                    {
                        Uri newAlmanac = DeBUtils.UriCreate(value.Value);
                        if (newAlmanac == null)
                        {
                            noChangeReason = $"Almanac link was invalid! ({value.Value})";
                            break;
                        }
                        await newScriptBuilder.SetScriptAlmanac(newAlmanac);
                        update = true;
                        break;
                    }
                    default:
                        break;
                }
            }
            if (!update)
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"No change was made! {noChangeReason}").AsEphemeral());
                return;
            }
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await newScriptBuilder.GetUpdatedResponse());
            return;
        }
    }
    private void NewPage(PageInfo newPage)
    {
        int lastPage = PageIndex - 1;
        if (HasBack && BackPages[lastPage] == newPage)
        {
            PageIndex = lastPage;
            return;
        }
        bool notLast = HasForward;
        PageIndex++;
        if (notLast)
        {
            if (BackPages[PageIndex] == newPage)
            {
                return;
            }
            BackPages.RemoveRange(PageIndex, BackPages.Count - PageIndex);
        }
        BackPages.Add(newPage);
    }
    internal static DiscordModalBuilder CreateInitialModal()
    {
        return new DiscordModalBuilder().WithTitle("Add New Character").WithCustomId("deBOTCEditCharacterModalNew").AddTextInput(new DiscordTextInputComponent("deBOTCEditCharacterModalNewName", "name me...", required: false, max_length: 50), "Script Name", "If you wish to create a script from scratch, enter your desired name here. It can be changed later.").AddTextInput(new("deBOTCEditCharacterModalNewAuthor", "author me...", required: false, max_length: 50), "Script Author", "If you wish to create a script from scratch, enter the author here. It can be changed later.").AddCheckbox(new("deBOTCEditCharacterModalNewNickname"), "Use Discord Nickname", "Selecting this will set the author to whatever your Discord nickname is in this server").AddFileUpload(new DiscordFileUploadComponent("deBOTCEditCharacterModalNewFile", 0, 1, false), "Script Json", "Add a new script by uploading a complete script .json file");
    }
    private static DiscordModalBuilder CreateChangeModal(string type, CustomScriptData scriptData)
    {
        string value = null;
        int? max = null;
        string desc = null;
        switch (type)
        {
            case "Name":
            {
                value = scriptData.Name;
                max = 50;
                desc = "Enter the name of this script.";
                break;
            }
            case "Author":
            {
                value = scriptData.Author;
                max = 50;
                desc = "Enter the author of this script.";
                break;
            }
            case "Logo":
            {
                value = scriptData.Logo?.ToString();
                max = 250;
                desc = "Enter an image link. If the link syntax is incorrect, the logo will remain unchanged.";
                break;
            }
            case "Background":
            {
                value = scriptData.Background?.ToString();
                max = 250;
                desc = "Enter an image link. If the link syntax is incorrect, the background will remain unchanged.";
                break;
            }
            case "Almanac":
            {
                value = scriptData.Almanac?.ToString();
                max = 250;
                desc = "Enter a webpage link. If the link syntax is incorrect, the almanac will remain unchanged.";
                break;
            }
        }
        return new DiscordModalBuilder().WithTitle($"Change Script {type}").WithCustomId($"deBOTCEditCharacterModalChange{type}").AddTextInput(new($"deBOTCEditCharacterModalChange{type}Value", value: value, max_length: max), $"New {type}", desc);
    }
    private async Task<DiscordInteractionResponseBuilder> GetUpdatedResponse()
    {
        return new DiscordInteractionResponseBuilder(await GetUpdatedMessage()).AsEphemeral();
    }
    private async Task<DiscordMessageBuilder> GetUpdatedMessage()
    {
        return await PageInfo.CreateInfoMessage(this);
    }
    private async Task SetCharacterId(string newId)
    {
        string oldId = Character.Id;
        DeBOTCBot.Cache.Remove(string.Join('\t', ServerId, oldId));
        Character.Id = newId;
        DeBOTCBot.Cache.Set(string.Join('\t', ServerId, Character.Id), Character);
        await DataStorage.SetCustomCharacterId(ServerId, oldId, Character.Id);
    }
    private async Task SetCharacterName(string newName)
    {
        Character.Name = newName;
        await DataStorage.SetCustomCharacterName(ServerId, Character.Id, Character.Name);
    }
    private async Task SetCharacterTeam(Team newTeam)
    {
        Character.Team = newTeam;
        await DataStorage.SetCustomCharacterTeam(ServerId, Character.Id, newTeam);
    }
    private async Task SetCharacterAbility(string ability)
    {
        Character.Ability = ability;
        await DataStorage.SetCustomCharacterAbility(ServerId, Character.Id, Character.Ability);
    }
    private async Task SetCharacterImages(Uri[] newImages)
    {
        Character.Images = newImages;
        await DataStorage.SetCustomCharacterImages(ServerId, Character.Id, Character.Images);
    }
    private async Task SetCharacterFlavour(string newFlavour)
    {
        Character.Flavour = newFlavour;
        await DataStorage.SetCustomCharacterFlavour(ServerId, Character.Id, Character.Flavour);
    }
    private async Task SetCharacterFirstNight(int newFirstNight)
    {
        Character.FirstNight = newFirstNight;
        await DataStorage.SetCustomCharacterFirstNight(ServerId, Character.Id, Character.FirstNight);
    }
    private async Task SetCharacterFirstNightReminder(string newFirstNightReminder)
    {
        Character.FirstNightReminder = newFirstNightReminder;
        await DataStorage.SetCustomCharacterFirstNightReminder(ServerId, Character.Id, Character.FirstNightReminder);
    }
    private async Task SetCharacterOtherNight(int newOtherNight)
    {
        Character.OtherNight = newOtherNight;
        await DataStorage.SetCustomCharacterOtherNight(ServerId, Character.Id, Character.OtherNight);
    }
    private async Task SetCharacterOtherNightReminder(string newOtherNightReminder)
    {
        Character.OtherNightReminder = newOtherNightReminder;
        await DataStorage.SetCustomCharacterOtherNightReminder(ServerId, Character.Id, Character.OtherNightReminder);
    }
    private async Task SetCharacterLocalReminders(string[] newLocalReminders)
    {
        Character.Reminders = newLocalReminders;
        await DataStorage.SetCustomCharacterLocalReminders(ServerId, Character.Id, Character.Reminders);
    }
    private async Task SetCharacterGlobalReminders(string[] newGlobalReminders)
    {
        Character.GlobalReminders = newGlobalReminders;
        await DataStorage.SetCustomCharacterGlobalReminders(ServerId, Character.Id, Character.GlobalReminders);
    }
    private async Task SetCharacterSetup(bool newSetup)
    {
        Character.Setup = newSetup;
        await DataStorage.SetCustomCharacterSetup(ServerId, Character.Id, Character.Setup);
    }
    private async Task SetCharacterJinxes(Jinx[] newJinxes)
    {
        Character.Jinxes = newJinxes;
        newJinxes = Character.Jinxes;
        for (int i = 0; i < newJinxes.Length; i++)
        {
            Jinx jinx = newJinxes[i];
            Character jinxedCharacter = await DataStorage.GetCustomCharacter(ServerId, jinx.Id);
            if (jinxedCharacter == null)
            {
                continue;
            }
            jinxedCharacter.Jinxes = [.. jinxedCharacter.Jinxes, new(Character.Id, jinx.Reason)];
            await DataStorage.SetCustomCharacterJinxes(ServerId, jinxedCharacter.Id, jinxedCharacter.Jinxes);
        }
        await DataStorage.SetCustomCharacterJinxes(ServerId, Character.Id, newJinxes);
    }
    private async Task SetCharacterIntegrations(CharacterIntegration[] newIntegrations)
    {
        Character.Special = newIntegrations;
        await DataStorage.SetCustomCharacterIntegrations(ServerId, Character.Id, Character.Special);
    }
}
internal class CharacterBrowserBuilder(ulong serverId, ulong? linkedId = null)
{
    internal readonly struct PageInfo(Team? team = null, string edition = null, bool view = true, int page = 0)
    {
        internal bool View { get; } = view;
        internal int SubPage { get; } = page;
        internal Team? Team { get; } = team;
        internal string Edition { get; } = edition;
        internal PageInfo NewSubPage(bool next)
        {
            return new(Team, Edition, View, next ? SubPage + 1 : SubPage - 1);
        }
        internal PageInfo NewFilterPage(Team? newTeam, string newEdition)
        {
            return newTeam == Team && newEdition == Edition ? this : new(newTeam, newEdition, View);
        }
        internal PageInfo NewViewPage(bool newView)
        {
            return newView == View ? this : new(Team, Edition, newView, SubPage);
        }
        internal static async Task<DiscordMessageBuilder> CreateInfoMessage(CharacterBrowserBuilder builder)
        {
            return await builder.Current.CreateInfoMessage(builder.ServerId, builder.LinkedId.HasValue, builder.LinkedCharacters, builder.HasForward, builder.HasBack);
        }
        internal async Task<DiscordMessageBuilder> CreateInfoMessage(ulong serverId, bool hasLinked, string[] existingCharacters, bool hasForward = false, bool hasBack = false)
        {
            return await CreateCharacterBrowserMessage(serverId, hasLinked, View, Team, Edition, existingCharacters, hasForward, hasBack, SubPage);
        }
        private static async Task<DiscordMessageBuilder> CreateCharacterBrowserMessage(ulong serverId, bool hasLinked, bool view, Team? team, string edition, string[] existingCharacters, bool hasForward, bool hasBack, int subPage)
        {
            string[] names = await DataStorage.GetAnyCharacterNames(serverId, team, edition);
            string[] ids = await DataStorage.GetAnyCharacterIds(serverId, team, edition);
            List<DiscordButtonComponent> buttons = [new(DiscordButtonStyle.Secondary, "deBOTCCharacterBrowserBack", string.Empty, !hasBack, new("⏪")), new(DiscordButtonStyle.Secondary, "deBOTCCharacterBrowserForward", string.Empty, !hasForward, new("⏩"))];
            List<DiscordComponent> components = [];
            StringBuilder newString = new("# Character Browser");
            bool hasEdition = edition != null;
            if (hasEdition)
            {
                newString.Append("\n## ").Append(edition.CapsFirst());
            }
            if (team.HasValue)
            {
                if (!hasEdition)
                {
                    newString.Append("\n##");
                }
                newString.Append(' ').Append(team.Value);
                if (names.Length > 1 && team > Game.Team.Townsfolk && team < Game.Team.Fabled)
                {
                    newString.Append('s');
                }
            }
            components.Add(new DiscordSectionComponent(newString.ToString(), new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterBrowserToggle", view ? "Add/Remove Characters" : "View Characters", !hasLinked)));
            components.Add(new DiscordSeparatorComponent(true));
            newString.Clear();
            int collectionSize = names.Length;
            if (collectionSize == 0)
            {
                newString.Append("No Characters!");
            }
            else
            {
                int limit = 8;
                int startIndex = subPage * limit;
                int endAt = Math.Min(startIndex + limit, collectionSize);
                if (view || !hasLinked)
                {
                    for (int i = startIndex; i < endAt; i++)
                    {
                        components.Add(new DiscordSectionComponent(names[i], new DiscordButtonComponent(DiscordButtonStyle.Secondary, "deBOTCCharacterBrowserCharacter" + ids[i], "View")));
                    }
                }
                else
                {
                    for (int i = startIndex; i < endAt; i++)
                    {
                        string id = ids[i];
                        DiscordButtonComponent characterButton;
                        if (existingCharacters.Contains(id))
                        {
                            characterButton = new(DiscordButtonStyle.Danger, "deBOTCCharacterBrowserRemove" + id, "Remove");
                        }
                        else
                        {
                            characterButton = new(DiscordButtonStyle.Success, "deBOTCCharacterBrowserAdd" + id, "Add");
                        }
                        components.Add(new DiscordSectionComponent(names[i], characterButton));
                    }
                }
                buttons.Add(new(DiscordButtonStyle.Secondary, "deBOTCCharacterBrowserFilter", "Filter"));
                if (collectionSize > limit)
                {
                    buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCCharacterBrowserPageBack", "Page " + subPage, subPage == 0));
                    buttons.Add(new(DiscordButtonStyle.Primary, "deBOTCCharacterBrowserPageNext", "Page " + (subPage + 2), endAt == collectionSize));
                }
            }
            components.Add(new DiscordActionRowComponent([new DiscordButtonComponent(DiscordButtonStyle.Primary, "deBOTCCharacterBrowserNewCustom", "Create Custom Character", view)]));
            components.Add(new DiscordActionRowComponent(buttons));
            return new DiscordMessageBuilder().EnableV2Components().AddContainerComponent(new(components, color: DeBUtils.Script));
        }
        public override readonly bool Equals(object obj)
        {
            return obj is PageInfo page && SubPage == page.SubPage && Team == page.Team && Edition == page.Edition;
        }
        public static bool operator == (PageInfo left, PageInfo right)
        {
            return left.Equals(right);
        }
        public static bool operator != (PageInfo left, PageInfo right)
        {
            return !left.Equals(right);
        }
        public override readonly int GetHashCode()
        {
            return SubPage.GetHashCode() + Team.GetHashCode() + Edition.GetHashCode();
        }
    }
    internal ulong ServerId { get; } = serverId;
    internal ulong? LinkedId { get; } = linkedId;
    internal string[] LinkedCharacters
    {
        get
        {
            if (!LinkedId.HasValue || !DeBOTCBot.Cache.TryGetValue(LinkedId.Value, out object linkedBuilder) || linkedBuilder == null)
            {
                return [];
            }
            switch (linkedBuilder)
            {
                case EditScriptBuilder editScriptBuilder:
                {
                    return editScriptBuilder.Script.AllIds;
                }
                default:
                    return [];
            }
        }
    }
    private List<PageInfo> BackPages { get; } = [new()];
    private int PageIndex { get; set; } = 0;
    internal PageInfo Current => BackPages[PageIndex];
    private bool HasForward => PageIndex < BackPages.Count - 1;
    private bool HasBack => BackPages.Count > 0 && PageIndex > 0;
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        if (!DeBOTCBot.Cache.TryGetValue(args.Message.Id, out CharacterBrowserBuilder characterBrowserBuilder))
        {
            throw new KeyNotFoundException($"Could not find character browser builder with ID \"{args.Message.Id}\"!");
        }
        ServerInfo info = DeBOTCBot.Servers[args.Guild.Id];
        bool update = false;
        bool modal = false;
        PageInfo page = characterBrowserBuilder.Current;
        switch (id)
        {
            case "Back":
            {
                characterBrowserBuilder.PageIndex--;
                update = true;
                break;
            }
            case "Forward":
            {
                characterBrowserBuilder.PageIndex++;
                update = true;
                break;
            }
            case "PageBack":
            {
                characterBrowserBuilder.NewPage(page.NewSubPage(false));
                update = true;
                break;
            }
            case "PageNext":
            {
                characterBrowserBuilder.NewPage(page.NewSubPage(true));
                update = true;
                break;
            }
            case "Refresh":
            {
                update = true;
                break;
            }
            case "Filter":
            {
                await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, await CreateFilterModal(page.Team, page.Edition));
                modal = true;
                break;
            }
            case "Toggle":
            {
                characterBrowserBuilder.NewPage(page.NewViewPage(!page.View));
                update = true;
                break;
            }
            case "NewCustom":
            {
                //send custom character creator initial modal

                //await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.Modal, );
                //modal = true;
                break;
            }
            default:
            {
                if (id.StartsWith("Character"))
                {
                    string characterId = id["Character".Length..];
                    Character character = await DataStorage.GetAnyCharacter(characterId, args.Guild.Id);
                    if (character == null)
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent($"Character \"{characterId}\" could not be found!").AsEphemeral());
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder(await CharacterInfoBuilder.InitialMessage(character, true)).AsEphemeral());
                    DiscordMessage message = await args.Interaction.GetOriginalResponseAsync();
                    await info.AddCharacterInfoBuilder(message.Id, new(message, character), true);
                    break;
                }
                if (id.StartsWith("Add"))
                {
                    string characterId = id["Add".Length..];
                    if (await characterBrowserBuilder.AddRemoveLinkedCharacter(false, characterId))
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Successfully added character, please refresh the original message to see the change!").AsEphemeral());
                        update = true;
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Failed to add character!").AsEphemeral());
                    break;
                }
                if (id.StartsWith("Remove"))
                {
                    string characterId = id["Remove".Length..];
                    if (await characterBrowserBuilder.AddRemoveLinkedCharacter(true, characterId))
                    {
                        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Successfully removed character, please refresh the original message to see the change!").AsEphemeral());
                        update = true;
                        break;
                    }
                    await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("Failed to remove character!").AsEphemeral());
                    break;
                }
                throw new ArgumentException("Button ID was invalid!", id);
            }
        }
        if (!update)
        {
            return modal;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await characterBrowserBuilder.GetUpdatedResponse());
        return false;
    }
    internal static async Task Modal(ModalSubmittedEventArgs args, string id)
    {
        if (!DeBOTCBot.Cache.TryGetValue(args.Interaction.Message.Id, out CharacterBrowserBuilder characterBrowserBuilder))
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder().WithContent("This character browser may have expired!").AsEphemeral());
            return;
        }
        if (id != "Filter" || !args.Values.TryGetValue("deBOTCCharacterBrowserModalFilterEdition", out RadioGroupModalSubmission editionRadio) || !args.Values.TryGetValue("deBOTCCharacterBrowserModalFilterTeam", out RadioGroupModalSubmission teamRadio))
        {
            return;
        }
        characterBrowserBuilder.NewPage(characterBrowserBuilder.Current.NewFilterPage(DeBUtils.EnumParseNullable<Team>(teamRadio.Value, true), editionRadio.Value == "None" ? null : editionRadio.Value));
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, await characterBrowserBuilder.GetUpdatedResponse());
    }
    private void NewPage(PageInfo newPage)
    {
        int lastPage = PageIndex - 1;
        if (HasBack && BackPages[lastPage] == newPage)
        {
            PageIndex = lastPage;
            return;
        }
        bool notLast = HasForward;
        PageIndex++;
        if (notLast)
        {
            if (BackPages[PageIndex] == newPage)
            {
                return;
            }
            BackPages.RemoveRange(PageIndex, BackPages.Count - PageIndex);
        }
        BackPages.Add(newPage);
    }
    private async Task<bool> AddRemoveLinkedCharacter(bool remove, string id)
    {
        if (!LinkedId.HasValue || !DeBOTCBot.Cache.TryGetValue(LinkedId.Value, out object linkedBuilder) || linkedBuilder == null)
        {
            return false;
        }
        switch (linkedBuilder)
        {
            case EditScriptBuilder editScriptBuilder:
            {
                return remove ? await editScriptBuilder.RemoveScriptCharacter(id) : await editScriptBuilder.AddScriptCharacter(id);
            }
            default:
                return false;
        }
    }
    internal static async Task<DiscordModalBuilder> CreateFilterModal(Team? teamFilter, string editionFilter)
    {
        List<DiscordRadioGroupOption> teamOptions = [new("None", "None", selectedByDefault: teamFilter == null)];
        for (Team i = Team.Townsfolk; i <= Team.Loric; i++)
        {
            string value = i.ToString();
            teamOptions.Add(new(value, value, selectedByDefault: teamFilter == i));
        }
        List<DiscordRadioGroupOption> editionOptions = [new("None", "None", selectedByDefault: editionFilter == null)];
        string[] editions = await DataStorage.GetEditions();
        for (int i = 0; i < editions.Length; i++)
        {
            string edition = editions[i];
            editionOptions.Add(new(edition, edition.CapsFirst(), selectedByDefault: editionFilter == edition));
        }
        editionOptions.Add(new("custom", "Custom", selectedByDefault: editionFilter == "custom"));
        return new DiscordModalBuilder().WithTitle("Filter Character Browser").WithCustomId("deBOTCCharacterBrowserModalFilter").AddRadioGroup(new("deBOTCCharacterBrowserModalFilterTeam", teamOptions, true), "Filter by Team").AddRadioGroup(new("deBOTCCharacterBrowserModalFilterEdition", editionOptions, true), "Filter by Edition");
    }
    private async Task<DiscordInteractionResponseBuilder> GetUpdatedResponse()
    {
        return new DiscordInteractionResponseBuilder(await GetUpdatedMessage()).AsEphemeral();
    }
    private async Task<DiscordMessageBuilder> GetUpdatedMessage()
    {
        return await PageInfo.CreateInfoMessage(this);
    }
}
internal static class RestoreBuilder
{
    internal static async Task<bool> Interaction(ComponentInteractionCreatedEventArgs args, string id)
    {
        if (!id.StartsWith("Backup") || !int.TryParse(id["Backup".Length..], out int backupID))
        {
            return false;
        }
        if (await DataStorage.RestoreBackup(backupID))
        {
            await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, new DiscordInteractionResponseBuilder().EnableV2Components().AddTextDisplayComponent($"Successfully restored database from backup {backupID}!"));
            return false;
        }
        await args.Interaction.CreateResponseAsync(DiscordInteractionResponseType.UpdateMessage, new DiscordInteractionResponseBuilder().EnableV2Components().AddTextDisplayComponent($"Failed to restore database from backup {backupID}!"));
        return false;
    }
    internal static DiscordMessageBuilder CreateRestoreMessage()
    {
        DiscordMessageBuilder builder = new DiscordMessageBuilder().EnableV2Components();
        Dictionary<int, DateTime> backups = DataStorage.GetBackups();
        int[] ordered = [..backups.Keys];
        Array.Sort(ordered);
        List<DiscordComponent> components = [];
        StringBuilder newString = new();
        for (int i = 0; i < DataStorage.BackupLimit; i++)
        {
            newString.Clear().Append("Backup ").Append(i + 1);
            if (backups.TryGetValue(i + 1, out DateTime lastEditedAt))
            {
                newString.Append(" (").Append(lastEditedAt).Append(')');
            }
            components.Add(new DiscordSectionComponent(new DiscordTextDisplayComponent(newString.ToString()), new DiscordButtonComponent(DiscordButtonStyle.Primary, $"deBOTCRestoreBackup{i + 1}", "Restore", i >= ordered.Length)));
        }
        builder.AddContainerComponent(new DiscordContainerComponent(components));
        return builder;
    }
}