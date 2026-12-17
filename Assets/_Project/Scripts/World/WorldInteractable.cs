using UnityEngine;

public enum WorldInteractionKind
{
    ApartmentDoor,
    StreetHome,
    StreetFastFood,
    StreetPetShop,
    StreetGrocery,
    FastFoodExit,
    Bed,
    Fridge,
    Shower,
    Phone,
    Pet,
    DeliveryBox,
    CashRegister,
    CourierBoard,
    CourierPickup,
    CourierDropoff,
    BikeRental
}

[DisallowMultipleComponent]
public class WorldInteractable : MonoBehaviour
{
    public WorldInteractionKind kind;
    public string displayName = "Объект";
    [TextArea] public string description = "";
    [Min(0)] public int variantIndex = 0;

    public string Prompt
    {
        get
        {
            string label = string.IsNullOrWhiteSpace(displayName) ? gameObject.name : displayName;
            return "E — " + label;
        }
    }
}
