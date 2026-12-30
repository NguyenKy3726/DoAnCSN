using System;
using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    [Serializable]
    public struct ResourcePrefabEntry
    {
        public string nodeId;
        public GameObject prefab;
    }

    [Serializable]
    public struct AnimalPrefabEntry
    {
        public string animalId;
        public GameObject prefab;
    }

    /// <summary>
    /// Danh mục Flyweight giúp hệ thống Save/Load tra cứu ngược itemId / buildingId / petId / nodeId / animalId
    /// về đúng ScriptableObject & Prefab (Zero-Hardcode, không dùng đường dẫn Resources cố định).
    /// </summary>
    [CreateAssetMenu(fileName = "SaveCatalog_Default", menuName = "SurvivalGame/Data/Save Catalog")]
    public class SaveCatalogSO : ScriptableObject
    {
        public List<ItemDataSO> items = new List<ItemDataSO>();
        public List<BuildingDataSO> buildings = new List<BuildingDataSO>();
        public List<PetDataSO> pets = new List<PetDataSO>();
        public List<CharacterDataSO> characters = new List<CharacterDataSO>();
        public List<ResourcePrefabEntry> resourcePrefabs = new List<ResourcePrefabEntry>();
        public List<AnimalPrefabEntry> animalPrefabs = new List<AnimalPrefabEntry>();

        private Dictionary<string, ItemDataSO> _itemMap;
        private Dictionary<string, BuildingDataSO> _buildingMap;
        private Dictionary<string, PetDataSO> _petMap;
        private Dictionary<string, CharacterDataSO> _characterMap;
        private Dictionary<string, GameObject> _resourcePrefabMap;
        private Dictionary<string, GameObject> _animalPrefabMap;

        public void BuildLookup()
        {
            _itemMap = new Dictionary<string, ItemDataSO>();
            for (int i = 0; i < items.Count; i++)
            {
                ItemDataSO item = items[i];
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                    _itemMap[item.itemId] = item;
            }

            _buildingMap = new Dictionary<string, BuildingDataSO>();
            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingDataSO b = buildings[i];
                if (b != null && !string.IsNullOrEmpty(b.buildingId))
                    _buildingMap[b.buildingId] = b;
            }

            _petMap = new Dictionary<string, PetDataSO>();
            for (int i = 0; i < pets.Count; i++)
            {
                PetDataSO p = pets[i];
                if (p != null && !string.IsNullOrEmpty(p.petId))
                    _petMap[p.petId] = p;
            }

            _characterMap = new Dictionary<string, CharacterDataSO>();
            if (characters != null)
            {
                for (int i = 0; i < characters.Count; i++)
                {
                    CharacterDataSO c = characters[i];
                    if (c != null && !string.IsNullOrEmpty(c.characterId))
                        _characterMap[c.characterId] = c;
                }
            }

            _resourcePrefabMap = new Dictionary<string, GameObject>();
            if (resourcePrefabs != null)
            {
                for (int i = 0; i < resourcePrefabs.Count; i++)
                {
                    ResourcePrefabEntry entry = resourcePrefabs[i];
                    if (entry.prefab != null && !string.IsNullOrEmpty(entry.nodeId))
                        _resourcePrefabMap[entry.nodeId] = entry.prefab;
                }
            }

            _animalPrefabMap = new Dictionary<string, GameObject>();
            if (animalPrefabs != null)
            {
                for (int i = 0; i < animalPrefabs.Count; i++)
                {
                    AnimalPrefabEntry entry = animalPrefabs[i];
                    if (entry.prefab != null && !string.IsNullOrEmpty(entry.animalId))
                        _animalPrefabMap[entry.animalId] = entry.prefab;
                }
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

        public CharacterDataSO FindCharacter(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            if (_characterMap == null) BuildLookup();
            return _characterMap.TryGetValue(characterId, out CharacterDataSO res) ? res : null;
        }

        public GameObject FindResourcePrefab(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return null;
            if (_resourcePrefabMap == null) BuildLookup();
            return _resourcePrefabMap.TryGetValue(nodeId, out GameObject prefab) ? prefab : null;
        }

        public GameObject FindAnimalPrefab(string animalId)
        {
            if (string.IsNullOrEmpty(animalId)) return null;
            if (_animalPrefabMap == null) BuildLookup();
            return _animalPrefabMap.TryGetValue(animalId, out GameObject prefab) ? prefab : null;
        }
    }
}