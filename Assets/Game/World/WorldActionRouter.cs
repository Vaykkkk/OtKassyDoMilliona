using UnityEngine;

namespace OtKassy.Game
{
    public static class WorldActionRouter
    {
        public static void Execute(InteractionTarget target)
        {
            if (target == null || GameRuntime.Instance == null || GameHud.Instance == null) return;
            if (!string.IsNullOrEmpty(target.DestinationScene))
            {
                GameRuntime.Instance.Travel(target.DestinationScene, target.DestinationSpawn);
                return;
            }

            switch (target.Kind)
            {
                case InteractionKind.Bed:
                    GameHud.Instance.OpenSleep();
                    break;
                case InteractionKind.Fridge:
                    GameHud.Instance.OpenFood();
                    break;
                case InteractionKind.Shower:
                    GameRuntime.Instance.Shower();
                    GameHud.Instance.OpenMessage("ДУШ", "Ты принял душ. Гигиена восстановлена.");
                    break;
                case InteractionKind.Phone:
                    GameHud.Instance.OpenPhone();
                    break;
                case InteractionKind.CashRegister:
                    GameHud.Instance.OpenCashier();
                    break;
                case InteractionKind.PetCounter:
                    GameHud.Instance.OpenPetShop();
                    break;
                case InteractionKind.GroceryShelf:
                    GameHud.Instance.OpenGrocery();
                    break;
                default:
                    GameHud.Instance.OpenMessage("ВЗАИМОДЕЙСТВИЕ", target.Prompt);
                    break;
            }
        }
    }
}
