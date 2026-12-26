namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Every sound of the game, one for each line of design/gdd/asmr-audio.md, rule 4. The sound bank keeps the
    /// numbers, so add new ones at the end and never change one.
    /// </summary>
    /// <example><code>var call = new SoundCall(SoundId.Paid, step);</code></example>
    public enum SoundId
    {
        /// <summary>No sound.</summary>
        None = 0,

        /// <summary>A step of the shopkeeper.</summary>
        ShopkeeperStep = 1,

        /// <summary>The shopkeeper stands still.</summary>
        ShopkeeperStop = 2,

        /// <summary>A step of a customer.</summary>
        CustomerStep = 3,

        /// <summary>The shopkeeper steps into a ring.</summary>
        RingEntered = 4,

        /// <summary>The motorbike drives in.</summary>
        BikeArrives = 5,

        /// <summary>The motorbike honks and drives off.</summary>
        BikeLeaves = 6,

        /// <summary>A box lands on the floor.</summary>
        BoxLanded = 7,

        /// <summary>The shopkeeper picks up a box.</summary>
        BoxPickedUp = 8,

        /// <summary>A unit flies to the shelf. Goes up the scale.</summary>
        ItemFlew = 9,

        /// <summary>A shiny paper bag.</summary>
        MaterialWrapper = 10,

        /// <summary>A can.</summary>
        MaterialCan = 11,

        /// <summary>A bag of snacks.</summary>
        MaterialSnackBag = 12,

        /// <summary>Small hard candy.</summary>
        MaterialCandy = 13,

        /// <summary>An empty box folds.</summary>
        BoxEmptied = 14,

        /// <summary>The last unit lands on a shelf that is now full.</summary>
        ShelfFull = 15,

        /// <summary>The light of the shop goes on.</summary>
        LightsOn = 16,

        /// <summary>A rooster far away, at dawn.</summary>
        Rooster = 17,

        /// <summary>The wind chime at the door.</summary>
        CustomerEntered = 18,

        /// <summary>A customer shrugs.</summary>
        Shrug = 19,

        /// <summary>A customer shows a heart.</summary>
        Heart = 20,

        /// <summary>The scanner beeps.</summary>
        Scan = 21,

        /// <summary>The bell of the till. Goes up the scale.</summary>
        Paid = 22,

        /// <summary>Coins fall into the till.</summary>
        TillCoins = 23,

        /// <summary>One small coin at the money.</summary>
        Coin = 24,

        /// <summary>A button or a cell is pressed.</summary>
        Press = 25,

        /// <summary>The computer goes on.</summary>
        PanelOpened = 26,

        /// <summary>Another tab of the panel.</summary>
        TabChanged = 27,

        /// <summary>The order or the purchase went through.</summary>
        Bought = 28,

        /// <summary>A bought piece reaches the decorate button.</summary>
        DecorArrived = 29,

        /// <summary>Something cannot be done. Soft and low, never a buzz.</summary>
        Rejected = 30,

        /// <summary>The camera rises to decorate.</summary>
        DecorateEntered = 31,

        /// <summary>The camera comes down again.</summary>
        DecorateExited = 32,

        /// <summary>A piece is lifted.</summary>
        DecorLifted = 33,

        /// <summary>A piece is put down.</summary>
        DecorDropped = 34,

        /// <summary>A piece turns.</summary>
        DecorRotated = 35,

        /// <summary>A piece goes back into the tray.</summary>
        DecorPutAway = 36,

        /// <summary>A step of the guide is done.</summary>
        GuideStepDone = 37,

        /// <summary>A notice appears.</summary>
        Notice = 38,

        /// <summary>The bread seller in the alley.</summary>
        AlleyBread = 39,

        /// <summary>A motorbike drives past.</summary>
        AlleyBike = 40,

        /// <summary>The sweet soup seller.</summary>
        AlleySweetSoup = 41,

        /// <summary>A bicycle bell.</summary>
        AlleyBell = 42,

        /// <summary>A dog, very far away.</summary>
        AlleyDog = 43,

        /// <summary>The seller of steamed buns.</summary>
        AlleyBuns = 44,

        /// <summary>A pack was opened: one soft note, played three times.</summary>
        PackOpened = 45,

        /// <summary>The sign of a shelf turned to other goods.</summary>
        ShelfChanged = 46,

        /// <summary>A broom sweeps a piece of litter away.</summary>
        Swept = 47,

        /// <summary>A guest drops a piece of litter: very soft.</summary>
        LitterDropped = 48,

        /// <summary>Tiptoe: a thief is in the shop.</summary>
        ThiefCame = 49,

        /// <summary>The thief is caught: a comic jump.</summary>
        ThiefCaught = 50,

        /// <summary>The thief is gone with goods.</summary>
        ThiefEscaped = 51,

        /// <summary>A guest sits down and eats noodles.</summary>
        Slurp = 52,

        /// <summary>The tune of the loudspeaker.</summary>
        StreetCall = 53,

        /// <summary>The loudspeaker of the sign with the code: the money has come.</summary>
        TingTing = 54,
    }
}
