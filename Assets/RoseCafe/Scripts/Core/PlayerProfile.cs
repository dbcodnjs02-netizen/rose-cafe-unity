using System;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>레벨, 경험치, 재화.</summary>
    public class PlayerProfile
    {
        readonly PlayerStartData rules;
        public int Level { get; private set; }
        public int Experience { get; private set; }
        public int Gold { get; private set; }
        public int Gems { get; private set; }
        public int ExperienceToNext => rules.ExperienceToNext(Level);
        public event Action Changed;
        /// <summary>레벨이 올랐다 (새 레벨)</summary>
        public event Action<int> LeveledUp;

        public PlayerProfile(PlayerStartData rules, PlayerSave save)
        {
            this.rules = rules;
            Level = Mathf.Max(1, save?.level ?? rules.level);
            Experience = Mathf.Max(0, save?.experience ?? rules.experience);
            Gold = Mathf.Max(0, save?.gold ?? rules.gold);
            Gems = Mathf.Max(0, save?.gems ?? rules.gems);
        }

        public void AddExperience(int amount)
        {
            Experience += Mathf.Max(0, amount);
            int before = Level;
            while (Experience >= ExperienceToNext) { Experience -= ExperienceToNext; Level++; }
            Changed?.Invoke();
            for (int l = before + 1; l <= Level; l++) LeveledUp?.Invoke(l);
        }

        public void AddGold(int amount) { Gold = Mathf.Max(0, Gold + amount); Changed?.Invoke(); }

        public void AddGems(int amount) { if (amount == 0) return; Gems = Mathf.Max(0, Gems + amount); Changed?.Invoke(); }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || Gold < amount) return false;
            Gold -= amount; Changed?.Invoke();
            return true;
        }

        public PlayerSave Export() => new PlayerSave { level = Level, experience = Experience, gold = Gold, gems = Gems };
    }
}
