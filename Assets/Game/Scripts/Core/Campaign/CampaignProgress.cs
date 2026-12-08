using System;
using System.Globalization;
using System.Text;

namespace IronPerimeter.Core
{
    /// <summary>
    /// Campaign save state: best star rating per stage (0 = not cleared). Stage 0 is always unlocked and clearing a
    /// stage unlocks the next one. Serialises to a short text so any storage (PlayerPrefs, a file) can hold it.
    /// </summary>
    public sealed class CampaignProgress
    {
        private const string Header = "v1";
        private const int MaxStars = 3;

        private readonly int[] _stars;

        public CampaignProgress(int stageCount)
        {
            if (stageCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stageCount));
            }

            _stars = new int[stageCount];
        }

        public int StageCount => _stars.Length;

        public int BestStars(int stage) => stage >= 0 && stage < _stars.Length ? _stars[stage] : 0;

        public bool IsCleared(int stage) => BestStars(stage) > 0;

        public bool IsUnlocked(int stage)
        {
            if (stage < 0 || stage >= _stars.Length)
            {
                return false;
            }

            return stage == 0 || IsCleared(stage - 1);
        }

        /// <summary>Index of the first stage that is unlocked but not cleared (the "continue" stage), or the last one when all are cleared.</summary>
        public int NextStageToPlay
        {
            get
            {
                for (var i = 0; i < _stars.Length; i++)
                {
                    if (!IsCleared(i))
                    {
                        return i;
                    }
                }

                return _stars.Length - 1;
            }
        }

        public int TotalStars
        {
            get
            {
                var total = 0;
                for (var i = 0; i < _stars.Length; i++)
                {
                    total += _stars[i];
                }

                return total;
            }
        }

        public bool HasNextStage(int stage) => stage + 1 < _stars.Length;

        /// <summary>Records a finished stage. Returns true when it unlocked a stage that was locked before.</summary>
        public bool RecordResult(int stage, bool won, int stars)
        {
            if (!won || !IsUnlocked(stage))
            {
                return false;
            }

            var earned = Math.Max(1, Math.Min(MaxStars, stars));
            var unlockedNew = HasNextStage(stage) && !IsCleared(stage);
            if (earned > _stars[stage])
            {
                _stars[stage] = earned;
            }

            return unlockedNew;
        }

        public string Serialize()
        {
            var sb = new StringBuilder(Header);
            for (var i = 0; i < _stars.Length; i++)
            {
                sb.Append(i == 0 ? ':' : ',').Append(_stars[i].ToString(CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }

        /// <summary>Loads a saved string. Corrupt or empty data yields a fresh save; stages added since saving start at 0.</summary>
        public static CampaignProgress Deserialize(string data, int stageCount)
        {
            var progress = new CampaignProgress(stageCount);
            if (string.IsNullOrEmpty(data) || !data.StartsWith(Header + ":", StringComparison.Ordinal))
            {
                return progress;
            }

            var parts = data.Substring(Header.Length + 1).Split(',');
            for (var i = 0; i < parts.Length && i < stageCount; i++)
            {
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var stars))
                {
                    return new CampaignProgress(stageCount);
                }

                progress._stars[i] = Math.Max(0, Math.Min(MaxStars, stars));
            }

            progress.Normalize();
            return progress;
        }

        // A stage can only hold stars if the one before it was cleared; drop anything inconsistent from hand-edited saves.
        private void Normalize()
        {
            for (var i = 1; i < _stars.Length; i++)
            {
                if (_stars[i] > 0 && _stars[i - 1] == 0)
                {
                    _stars[i] = 0;
                }
            }
        }
    }
}
