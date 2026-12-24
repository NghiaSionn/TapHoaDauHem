namespace TapHoa.Logic.Feature
{
    /// <summary>The lists of the computer panel.</summary>
    public enum PanelTab : byte
    {
        /// <summary>Boxes of goods.</summary>
        Goods,

        /// <summary>Decor.</summary>
        Decor,
    }

    /// <summary>What the panel is doing.</summary>
    public enum PanelState : byte
    {
        /// <summary>Not on the screen.</summary>
        Closed,

        /// <summary>On its way up. Cells take no touch yet.</summary>
        Opening,

        /// <summary>Cells take touches.</summary>
        Open,

        /// <summary>On its way down.</summary>
        Closing,
    }

    /// <summary>The computer panel for the systems below it. Rules: design/gdd/computer-panel.md. Main thread only.</summary>
    /// <example><code>panel.Close(); // before the decorate mode starts</code></example>
    public interface IComputerPanel
    {
        /// <summary>What the panel is doing.</summary>
        PanelState State { get; }

        /// <summary>True from the moment it starts to open until it starts to close.</summary>
        bool IsOpen { get; }

        /// <summary>The list on the panel, kept until the app is closed.</summary>
        PanelTab Tab { get; }

        /// <summary>Starts to close. Does nothing when it is not open.</summary>
        void Close();
    }
}
