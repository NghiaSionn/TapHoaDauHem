using System;
using System.Collections.Generic;
using System.Text;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>The texts that the screens show. New ones go to the end: the assets keep the numbers.</summary>
    public enum UiTextId
    {
        /// <summary>The game has stopped, and a tap starts it again.</summary>
        Fault,

        /// <summary>No save file could be read.</summary>
        SaveBroken,

        /// <summary>The save file is from a newer game.</summary>
        SaveFromNewerVersion,

        /// <summary>The tab of the computer panel that sells goods.</summary>
        GoodsTab,

        /// <summary>The tab of the computer panel that sells decor.</summary>
        DecorTab,

        /// <summary>How many pieces the player has. {0} is the number.</summary>
        OwnedCount,

        /// <summary>On the paper of the daily photo.</summary>
        PhotoTitle,

        /// <summary>On the paper of the daily photo. {0} is the number of the day.</summary>
        PhotoDay,

        /// <summary>The name of the shop, on the paper of the daily photo.</summary>
        ShopName,

        /// <summary>The cell of the computer panel with the photos.</summary>
        PhotoCell,

        /// <summary>The cell of the computer panel that sells the bigger shop.</summary>
        TierCell,

        /// <summary>On the cover while the shop is built again.</summary>
        TierWork,

        /// <summary>The notice in the bigger shop.</summary>
        ShopGrew,

        /// <summary>The same notice when some decor went to the tray.</summary>
        ShopGrewStowed,

        /// <summary>The switch that keeps the interface still.</summary>
        Calm,

        /// <summary>The switch for a big interface.</summary>
        Big,

        /// <summary>The button that starts a new shop.</summary>
        StartOver,

        /// <summary>The question before the shop is gone.</summary>
        StartOverQuestion,

        /// <summary>Yes, start over.</summary>
        StartOverYes,

        /// <summary>No, keep the shop.</summary>
        StartOverNo,

        /// <summary>On the cover while the shop starts over.</summary>
        StartOverWork,

        /// <summary>The line after goods were sold while the game was closed.</summary>
        SoldWhileAway,

        /// <summary>At the gift machine: the chance of a common toy.</summary>
        GiftCommon,

        /// <summary>At the gift machine: the chance of a rare toy, and when one comes for sure.</summary>
        GiftRare,

        /// <summary>At the gift machine: the chance of an epic toy, and when one comes for sure.</summary>
        GiftEpic,

        /// <summary>On an open egg with a toy that the player did not have.</summary>
        GiftNew,

        /// <summary>On an open egg with a toy that the player has.</summary>
        GiftAgain,

        /// <summary>On the button of the gift machine when there is nothing new in it.</summary>
        GiftAll,

        /// <summary>The level lets the player open more packs.</summary>
        NewGoods,

        /// <summary>The first helper has come.</summary>
        HelperCame,

        /// <summary>From now on people knock.</summary>
        SomebodyKnocks,

        /// <summary>There was an old packaging in a box.</summary>
        OldBox,

        /// <summary>The last level gave a ticket for the gift machine.</summary>
        TicketEarned,

        /// <summary>On a pack or a button that waits for a level. {0} is the level.</summary>
        LevelNeeded,

        /// <summary>The button for the next person.</summary>
        KnockButton,

        /// <summary>Instead of a price.</summary>
        KnockFree,

        /// <summary>The chance of a star. {0} is the percentage, {1} the number of knocks.</summary>
        KnockChance,

        /// <summary>The next one is a star for sure.</summary>
        KnockSure,

        /// <summary>No star is left.</summary>
        KnockPlain,

        /// <summary>Everybody has come.</summary>
        KnockAll,

        /// <summary>Under the person who works.</summary>
        AtCounter,

        /// <summary>Under a person who rests.</summary>
        Resting,

        /// <summary>Over the old packaging.</summary>
        OldPackagingTitle,

        /// <summary>Over the people.</summary>
        HelpersTitle,

        /// <summary>Beside the name of a star.</summary>
        StarName,

        /// <summary>Under the person who fills the shelves.</summary>
        AtShelves,

        /// <summary>Under the person who orders goods.</summary>
        AtOrders,

        /// <summary>From now on somebody may fill the shelves.</summary>
        ShelvesWork,

        /// <summary>From now on somebody may order goods.</summary>
        OrdersWork,

        /// <summary>Under the person who sweeps the floor.</summary>
        AtFloor,

        /// <summary>Guests drop litter from now on.</summary>
        LitterBegins,

        /// <summary>From now on somebody may sweep the floor.</summary>
        CleanerWorks,

        /// <summary>A thief is in the shop.</summary>
        ThiefCame,

        /// <summary>The thief is caught.</summary>
        ThiefCaught,

        /// <summary>The thief is gone with goods.</summary>
        ThiefEscaped,

        /// <summary>On the cover while a shelf of the player gets its new place.</summary>
        ShelfWork,

        /// <summary>A helper got faster.</summary>
        HelperGotBetter,

        /// <summary>Goods got a cup on their shelf.</summary>
        CupWon,

        /// <summary>A day of Tết, with a red envelope.</summary>
        TetCame,

        /// <summary>A day of the full moon festival, with a gift.</summary>
        MidAutumnCame,

        /// <summary>The whole alley wants one good. Its picture stands before the words.</summary>
        CrazeBegan,
    }

    /// <summary>
    /// Every text of the screens, in Vietnamese. The names of items are in the item catalog. Rules: ADR-0012,
    /// section 8.
    /// </summary>
    /// <example><code>label.text = texts.Get(UiTextId.Fault);</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Ui Texts")]
    public sealed class UiTextAsset : ScriptableObject
    {
        [SerializeField, Tooltip("One line for each text.")]
        private Line[] _lines = Array.Empty<Line>();

        /// <summary>Returns the text, or an empty one when it is missing. The data check finds those.</summary>
        public string Get(UiTextId id)
        {
            foreach (Line line in _lines)
            {
                if (line.Id == id) return line.Text;
            }

            return "";
        }

        /// <summary>Adds an Error for each text that is missing, there twice, has loose accents or no place for its number.</summary>
        /// <param name="problems">Gets the problems.</param>
        public void Check(List<DataProblem> problems)
        {
            foreach (UiTextId id in (UiTextId[])Enum.GetValues(typeof(UiTextId)))
            {
                Line[] found = Array.FindAll(_lines, line => line.Id == id);
                if (found.Length != 1) Add(problems, $"{id} is there {found.Length} times, not once");
                else if (string.IsNullOrWhiteSpace(found[0].Text)) Add(problems, $"{id} has no text");
                else if ((id == UiTextId.OwnedCount || id == UiTextId.PhotoDay || id == UiTextId.GiftCommon
                    || id == UiTextId.GiftRare || id == UiTextId.GiftEpic || id == UiTextId.LevelNeeded || id == UiTextId.KnockChance) && !found[0].Text.Contains("{0}"))
                {
                    Add(problems, $"{id} has no {{0}}, the place for the number");
                }
                else if (!found[0].Text.IsNormalized(NormalizationForm.FormC))
                {
                    Add(problems, $"{id} has loose accents, type it again with a Unicode keyboard");
                }
            }
        }

        private void Add(List<DataProblem> problems, string message) =>
            problems.Add(new DataProblem(Severity.Error, name, message));

        [Serializable]
        private struct Line
        {
            [Tooltip("Which text.")]
            public UiTextId Id;

            [TextArea, Tooltip("What the player reads.")]
            public string Text;
        }
    }
}
