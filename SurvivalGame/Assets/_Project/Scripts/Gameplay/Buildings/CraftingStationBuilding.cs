using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Trạm chế tạo T1-T4 (Worktable / Factory / Laboratory / Anvil).
    /// Tương tác Chuột phải trong tầm 1m phát sự kiện qua InteractionUIEvents (không chạm trực tiếp UI).
    /// </summary>
    public class CraftingStationBuilding : BaseBuilding
    {
        public int StationTier => _data != null ? Mathf.Clamp(_data.tier, 1, 4) : 1;

        public string StationKey
        {
            get
            {
                switch (StationTier)
                {
                    case 1: return "Worktable";
                    case 2: return "Factory";
                    case 3: return "Laboratory";
                    case 4: return "Anvil";
                    default: return "Worktable";
                }
            }
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : StationKey;
            return $"Chuột phải: Mở {display} (Tier {StationTier})";
        }

        public override void Interact(GameObject interactor)
        {
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
            InteractionUIEvents.RaiseStationPanelRequested(StationKey, this, interactor);
        }
    }
}