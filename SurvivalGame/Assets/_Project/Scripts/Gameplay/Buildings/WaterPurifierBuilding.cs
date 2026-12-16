using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Máy lọc nước: sở hữu WaterPurifierModel và mở bảng phụ qua InteractionUIEvents.
    /// </summary>
    public class WaterPurifierBuilding : BaseBuilding
    {
        public const string StationKey = "WaterPurifier";

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private int _debugPending;
        [SerializeField] private int _debugCompleted;
        [SerializeField] private float _debugProgress;

        public WaterPurifierModel Model { get; private set; }

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            CreateModelFromData();
        }

        protected override void Start()
        {
            base.Start();
            if (Model == null)
                CreateModelFromData();
        }

        protected override void Update()
        {
            base.Update();
            if (Model == null) return;

            Model.Tick(Time.deltaTime);
            _debugPending = Model.PendingInputCount;
            _debugCompleted = Model.CompletedOutputCount;
            _debugProgress = Model.NormalizedProgress;
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Máy lọc nước";
            int ready = Model != null ? Model.CompletedOutputCount : 0;
            return $"Chuột phải: Mở {display} (Nước sạch sẵn: {ready})";
        }

        public override void Interact(GameObject interactor)
        {
            if (Model == null)
                CreateModelFromData();

            InteractionUIEvents.RaiseStationPanelRequested(StationKey, this, interactor);
        }

        private void CreateModelFromData()
        {
            if (_data == null) return;

            Model = new WaterPurifierModel(
                _data.purifierInputItem,
                _data.purifierOutputItem,
                _data.purifierMaxQueue,
                _data.purifierDurationSeconds,
                _data.purifierDirectThirstRestore);
        }
    }
}