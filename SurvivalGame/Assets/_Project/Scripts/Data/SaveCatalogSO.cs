using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    /// <summary>
    /// Danh mục Flyweight giúp hệ thống Save/Load tra cứu ngược itemId / buildingId / petId
    /// về đúng ScriptableObject (Zero-Hardcode, không dùng đường dẫn Resources cố định).
    /// </summary>
    [CreateAssetMenu(fileName = "SaveCatalog_Default", menuName = "SurvivalGame/Data/Save Catalog")]
    public class SaveCatalogSO : ScriptableObject
    {
        public List<ItemDataSO> items = new List<ItemDataSO>();
        public List<BuildingDataSO> buildings = new List<BuildingDataSO>();
        public List<PetDataSO> pets = new List<PetDataSO>();

        private Dictionary<string, ItemDataSO> _itemMap;
        private Dictionary<string, BuildingDataSO> _buildingMap;
        private Dictionary<string, PetDataSO> _petMap;

        public void BuildLookup()
        {
            _itemMap = new Dictionary<string, ItemDataSO>();
            foreach (ItemDataSO item in items)
            {
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                    _itemMap[item.itemId] = item;
            }

            _buildingMap = new Dictionary<string, BuildingDataSO>();
            foreach (BuildingDataSO b in buildings)
            {
                if (b != null && !string.IsNullOrEmpty(b.buildingId))
                    _buildingMap[b.buildingId] = b;
            }

            _petMap = new Dictionary<string, PetDataSO>();
            foreach (PetDataSO p in pets)
            {
                if (p != null && !string.IsNullOrEmpty(p.petId))
                    _petMap[p.petId] = p;
            }
        }

        public ItemDataSO FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (_itemMap == null) BuildLookup();
            return _itemMap.TryGetValue(itemId, out ItemDataSO res) ? res : null;
        }

        public BuildingDataSO FindBuilding(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return null;
            if (_buildingMap == null) BuildLookup();
            return _buildingMap.TryGetValue(buildingId, out BuildingDataSO res) ? res : null;
        }

        public PetDataSO FindPet(string petId)
        {
            if (string.IsNullOrEmpty(petId)) return null;
            if (_petMap == null) BuildLookup();
            return _petMap.TryGetValue(petId, out PetDataSO res) ? res : null;
        }
    }
}