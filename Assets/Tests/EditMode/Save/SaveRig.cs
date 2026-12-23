using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>A SaveService with a real wallet, clock and JSON, on files in memory.</summary>
    /// <example><code>
    /// var rig = new SaveRig(new FakePart("layout"));
    /// rig.Start();
    /// rig.Run(seconds: 65);
    /// </code></example>
    internal sealed class SaveRig
    {
        /// <summary>One frame at 30 frames per second.</summary>
        public const float Frame = 1f / 30f;

        public SaveRig(params ISaveSection[] parts)
            : this(new FakeSaveStorage(), Array.Empty<ISaveUpgrade>(), parts)
        {
        }

        public SaveRig(ISaveStorage files)
            : this(files, Array.Empty<ISaveUpgrade>())
        {
        }

        public SaveRig(ISaveStorage files, IReadOnlyList<ISaveUpgrade> upgrades, params ISaveSection[] parts)
            : this(files, upgrades, true, parts)
        {
        }

        public SaveRig(
            ISaveStorage files, IReadOnlyList<ISaveUpgrade> upgrades, bool isDevelopmentBuild,
            params ISaveSection[] parts)
        {
            Storage = files as FakeSaveStorage;
            Wallet = new Wallet(Log, new FakeTuned<MoneyTuning>(new MoneyTuning(60)), Json);
            Clock = new GameClock(new FakeTuned<ClockTuning>(ClockSamples.Tuning()), Json, Log);
            Service = new SaveService(
                files, new SaveFormat(Json, "0.1.0", upgrades), WallClock, Tuning, Clock, Wallet, Wallet, Log,
                isDevelopmentBuild);
            Service.Register(Wallet);
            foreach (ISaveSection part in parts) Service.Register(part);
        }

        /// <summary>The files in memory. Null when the test brought other ones.</summary>
        public FakeSaveStorage Storage { get; }

        public JsonUtilityJson Json { get; } = new JsonUtilityJson();

        public FakeLog Log { get; } = new FakeLog();

        public FakeWallClock WallClock { get; } = new FakeWallClock();

        public FakeTuned<SaveTuning> Tuning { get; } =
            new FakeTuned<SaveTuning>(new SaveTuning(30f, 1f, 20f, 50f, 5f));

        public Wallet Wallet { get; }

        public GameClock Clock { get; }

        public SaveService Service { get; }

        /// <summary>Loads and finishes loading.</summary>
        public void Start()
        {
            Service.Load();
            Service.FinishLoading();
        }

        /// <summary>One frame: Tick, then Flush.</summary>
        public void RunFrame()
        {
            Service.Tick(Frame);
            Service.Flush();
        }

        public void Run(float seconds)
        {
            for (int i = 0; i < (int)Math.Round(seconds / Frame); i++) RunFrame();
        }

        /// <summary>The text of a file with these sections, saved at 20:00 on 23 December 2026.</summary>
        public string FileText(params (string Key, string Data)[] parts) => Json.Write(FileData(parts));

        public static SaveFileData FileData(params (string Key, string Data)[] parts) => new SaveFileData
        {
            format_version = 1,
            game_version = "0.1.0",
            last_save_time = "2026-12-23T20:00:00.0000000Z",
            sections = parts.Select(p => new SaveSectionData { key = p.Key, data = p.Data }).ToArray(),
        };

        public static (string Key, string Data) Money(int balance, int decorSpent = 0) =>
            ("money", $"{{\"v\":1,\"balance\":{balance},\"decor_spent\":{decorSpent}}}");

        /// <summary>The sections of a written text, by key.</summary>
        public Dictionary<string, string> Read(string text)
        {
            Json.TryRead(text, out SaveFileData file);
            return file.sections.ToDictionary(s => s.key, s => s.data);
        }

        /// <summary>The balance in a written text.</summary>
        public string MoneyIn(string text) => Read(text)["money"];
    }
}
