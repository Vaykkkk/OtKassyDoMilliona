using UnityEngine;

namespace OtKassy.Game
{
    public enum InteractionKind
    {
        None,
        ApartmentExit,
        StreetHome,
        StreetFastFood,
        StreetGrocery,
        StreetPetShop,
        ShopExit,
        Bed,
        Fridge,
        Shower,
        Phone,
        CashRegister,
        PetCounter,
        GroceryShelf
    }

    public sealed class InteractionTarget : MonoBehaviour
    {
        [SerializeField] private InteractionKind kind;
        [SerializeField] private string prompt = "Взаимодействовать";
        [SerializeField] private string destinationScene = "";
        [SerializeField] private string destinationSpawn = "Spawn_Default";

        public InteractionKind Kind => kind;
        public string Prompt => prompt;
        public string DestinationScene => destinationScene;
        public string DestinationSpawn => destinationSpawn;

        public void Configure(InteractionKind interactionKind, string interactionPrompt, string scene = "", string spawn = "Spawn_Default")
        {
            kind = interactionKind;
            prompt = interactionPrompt;
            destinationScene = scene;
            destinationSpawn = spawn;
        }
    }

    public sealed class SceneSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string spawnId = "Spawn_Default";
        public string SpawnId => spawnId;
        public void Configure(string id) { spawnId = id; }
    }
}
