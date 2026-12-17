using System;
using UnityEngine;

namespace OtKassy.Game
{
    public enum ShopType { FastFood, Grocery, PetStore }

    [Serializable]
    public sealed class ShopRecord
    {
        public string id;
        public string displayName;
        public string interiorScene;
        public ShopType type;
        public string subtitle;

        public ShopRecord(string id, string displayName, string interiorScene, ShopType type, string subtitle)
        {
            this.id = id;
            this.displayName = displayName;
            this.interiorScene = interiorScene;
            this.type = type;
            this.subtitle = subtitle;
        }
    }

    /// <summary>Single source of truth for shop names, labels and destination scenes.</summary>
    public static class ShopRegistry
    {
        public static readonly ShopRecord FastFood = new ShopRecord("fast_food", "БЫСТРЫЙ БИТ", "FastFoodInterior", ShopType.FastFood, "Горячие бургеры и быстрый сервис");
        public static readonly ShopRecord Grocery = new ShopRecord("grocery", "У ДОМА", "GroceryInterior", ShopType.Grocery, "Продукты на каждый день");
        public static readonly ShopRecord PetStore = new ShopRecord("pet_store", "ХВОСТ И УСЫ", "PetShopInterior", ShopType.PetStore, "Всё для домашних питомцев");

        public static ShopRecord Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (FastFood.id == id) return FastFood;
            if (Grocery.id == id) return Grocery;
            if (PetStore.id == id) return PetStore;
            return null;
        }
    }

    public sealed class ShopIdentity : MonoBehaviour
    {
        [SerializeField] private string shopId;
        [SerializeField] private string displayName;
        [SerializeField] private string interiorScene;
        [SerializeField] private ShopType type;

        public string ShopId => shopId;
        public string DisplayName => displayName;
        public string InteriorScene => interiorScene;
        public ShopType Type => type;

        public void Configure(ShopRecord record)
        {
            if (record == null) return;
            shopId = record.id;
            displayName = record.displayName;
            interiorScene = record.interiorScene;
            type = record.type;
        }
    }

    public sealed class FacadeSign : MonoBehaviour
    {
        [SerializeField] private string shopId;
        public string ShopId => shopId;
        public void Configure(string id) { shopId = id; }
    }
}
