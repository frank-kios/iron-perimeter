using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Saves campaign progress (stars per stage) locally in PlayerPrefs. No account, no network.</summary>
    public static class ProgressStore
    {
        public const string Key = "ironperimeter.campaign";

        public static CampaignProgress Load(int stageCount) =>
            CampaignProgress.Deserialize(PlayerPrefs.GetString(Key, string.Empty), stageCount);

        public static void Save(CampaignProgress progress)
        {
            PlayerPrefs.SetString(Key, progress.Serialize());
            PlayerPrefs.Save();
        }

        public static void Reset() => PlayerPrefs.DeleteKey(Key);
    }
}
