using System;

namespace SurvivalGame.Gameplay.Survival
{
    /// <summary>
    /// Pure C# Model theo dõi thống kê ván chơi (số ngày đã hoàn tất, số Zombie tiêu diệt)
    /// và kết toán thưởng sống sót đúng 1 lần duy nhất khi Game Over (FS-01).
    /// </summary>
    public class MatchStatsModel
    {
        private readonly int _spRewardPerCompletedDay;

        public int CurrentDay { get; private set; } = 1;
        public int CompletedDays => CurrentDay > 1 ? CurrentDay - 1 : 0;
        public int ZombiesKilled { get; private set; }
        public int FinalSurvivalRewardSP { get; private set; }
        public bool IsFinalized { get; private set; }

        public MatchStatsModel(int spRewardPerCompletedDay = 10)
        {
            _spRewardPerCompletedDay = spRewardPerCompletedDay < 0 ? 0 : spRewardPerCompletedDay;
        }

        public void SetCurrentDay(int day)
        {
            if (day >= 1) CurrentDay = day;
        }

        public void RegisterEnemyKilled()
        {
            if (!IsFinalized) ZombiesKilled++;
        }

        /// <summary>
        /// Kết toán thưởng sống sót đúng 1 lần duy nhất = CompletedDays * spRewardPerCompletedDay.
        /// Trả về true ở lần kết toán đầu tiên (tránh cộng trùng).
        /// </summary>
        public bool TryFinalizeMatch(int finalDay, out int rewardSP)
        {
            if (IsFinalized)
            {
                rewardSP = FinalSurvivalRewardSP;
                return false;
            }

            SetCurrentDay(finalDay);
            IsFinalized = true;
            FinalSurvivalRewardSP = CompletedDays * _spRewardPerCompletedDay;
            rewardSP = FinalSurvivalRewardSP;
            return true;
        }
    }
}
