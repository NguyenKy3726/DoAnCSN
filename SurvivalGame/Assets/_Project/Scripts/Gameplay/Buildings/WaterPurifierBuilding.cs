using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    public class WaterPurifierBuilding : BaseBuilding
    {
        public const string StationKey = "WaterPurifier";

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private int _debugRawUnits;
        [SerializeField] private int _debugCleanUnits;
        [SerializeField] private bool _debugWaitingDrain;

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
            _debugRawUnits = Model.RawWaterUnits;
            _debugCleanUnits = Model.CleanWaterUnits;
            _debugWaitingDrain = Model.IsWaitingForDrain;
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Máy lọc nước";
            int clean = Model != null ? Model.CleanWaterUnits : 0;
            int batch = Model != null ? Model.BatchSize : 10;
            return $"Chuột phải: Mở {display} ({clean}/{batch})";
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

            ItemDataSO bottleDirty = _data.purifierBottleDirtyItem != null ? _data.purifierBottleDirtyItem : _data.purifierInputItem;
            ItemDataSO bottleClean = _data.purifierBottleCleanItem != null ? _data.purifierBottleCleanItem : _data.purifierOutputItem;

            Model = new WaterPurifierModel(
                _data.purifierBottleEmptyItem,
                bottleDirty,
                bottleClean,
                _data.purifierBucketEmptyItem,
                _data.purifierBucketDirtyItem,
                _data.purifierBucketCleanItem,
                _data.purifierBatchSize,
                _data.purifierUnitsPerSecond);
        }
    }
}