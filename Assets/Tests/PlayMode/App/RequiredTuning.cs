using System.Collections.Generic;
using TapHoa.Game.Data;
using UnityEngine;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>The tuning assets that every GameRoot needs, with the numbers of the MVP.</summary>
    /// <example><code>SetField(root, "_tuningAssets", RequiredTuning.Create(_created));</code></example>
    internal static class RequiredTuning
    {
        /// <summary>Creates the assets and adds them to <paramref name="created"/>, for the test to destroy.</summary>
        public static TuningAsset[] Create(List<Object> created)
        {
            var assets = new TuningAsset[]
            {
                ScriptableObject.CreateInstance<MoneyTuningAsset>(),
                ScriptableObject.CreateInstance<ClockTuningAsset>(),
                ScriptableObject.CreateInstance<SaveTuningAsset>(),
                ScriptableObject.CreateInstance<SharedTuningAsset>(),
                ScriptableObject.CreateInstance<ShopkeeperTuningAsset>(),
                ScriptableObject.CreateInstance<CameraTuningAsset>(),
                ScriptableObject.CreateInstance<ShelfTuningAsset>(),
                ScriptableObject.CreateInstance<InteractionTuningAsset>(),
                ScriptableObject.CreateInstance<OrderingTuningAsset>(),
                ScriptableObject.CreateInstance<CarryTuningAsset>(),
                ScriptableObject.CreateInstance<UnlockTuningAsset>(),
                ScriptableObject.CreateInstance<CustomerTuningAsset>(),
                ScriptableObject.CreateInstance<RegularTuningAsset>(),
                ScriptableObject.CreateInstance<FunnyTuningAsset>(),
                ScriptableObject.CreateInstance<PhotoTuningAsset>(),
                ScriptableObject.CreateInstance<LightingAsset>(),
                ScriptableObject.CreateInstance<FallTuningAsset>(),
                ScriptableObject.CreateInstance<TierTuningAsset>(),
                ScriptableObject.CreateInstance<AlleyTuningAsset>(),
                ScriptableObject.CreateInstance<GiftTuningAsset>(),
                ScriptableObject.CreateInstance<LevelTuningAsset>(),
                ScriptableObject.CreateInstance<HelperTuningAsset>(),
                ScriptableObject.CreateInstance<LitterTuningAsset>(),
                ScriptableObject.CreateInstance<ThiefTuningAsset>(),
                ScriptableObject.CreateInstance<StarTuningAsset>(),
                ScriptableObject.CreateInstance<TrophyTuningAsset>(),
                ScriptableObject.CreateInstance<LookTuningAsset>(),
                ScriptableObject.CreateInstance<EatTuningAsset>(),
                ScriptableObject.CreateInstance<BasketTuningAsset>(),
                ScriptableObject.CreateInstance<QrPayTuningAsset>(),
                ScriptableObject.CreateInstance<ThoughtTuningAsset>(),
                ScriptableObject.CreateInstance<CrazeTuningAsset>(),
                ScriptableObject.CreateInstance<CallTuningAsset>(),
                ScriptableObject.CreateInstance<FestivalTuningAsset>(),
                ScriptableObject.CreateInstance<CheckoutTuningAsset>(),
                ScriptableObject.CreateInstance<DecorateTuningAsset>(),
                ScriptableObject.CreateInstance<PanelTuningAsset>(),
                ScriptableObject.CreateInstance<HudTuningAsset>(),
                ScriptableObject.CreateInstance<GuideTuningAsset>(),
                ScriptableObject.CreateInstance<AudioTuningAsset>(),
            };
            created.AddRange(assets);
            return assets;
        }
    }
}
