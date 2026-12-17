using System;
using System.Text;
using UnityEngine;

namespace OtKassy.Game
{
    public static class CashierService
    {
        [Serializable]
        public sealed class Product
        {
            public readonly string id;
            public readonly string title;
            public readonly int price;
            public Product(string id, string title, int price)
            {
                this.id = id;
                this.title = title;
                this.price = price;
            }
        }

        public static readonly Product[] Products =
        {
            new Product("burger", "Бургер", 320),
            new Product("fries", "Картофель фри", 140),
            new Product("cola", "Газированный напиток", 120),
            new Product("nuggets", "Наггетсы", 190),
            new Product("pie", "Пирожок", 95),
            new Product("combo", "Комбо-набор", 590)
        };

        public static void StartOrResume(GameData data)
        {
            if (data == null) return;
            if (!data.cashierShiftActive)
            {
                data.cashierShiftActive = true;
                data.cashierShiftPaid = false;
                data.cashierOrdersCompleted = 0;
                data.cashierPhase = 1;
                Clear(data.cashierCartCounts);
                GenerateOrder(data);
            }
            else if (!HasItems(data.cashierOrderCounts))
            {
                GenerateOrder(data);
            }
        }

        public static void AddProductToCart(GameData data, int index)
        {
            if (data == null || !data.cashierShiftActive || data.cashierPhase != 1) return;
            if (index < 0 || index >= Products.Length) return;
            if (data.cashierCartCounts[index] < 20)
                data.cashierCartCounts[index]++;
        }

        public static void RemoveProductFromCart(GameData data, int index)
        {
            if (data == null || !data.cashierShiftActive || data.cashierPhase != 1) return;
            if (index < 0 || index >= Products.Length) return;
            data.cashierCartCounts[index] = Mathf.Max(0, data.cashierCartCounts[index] - 1);
        }

        public static bool ConfirmCart(GameData data, out string message)
        {
            message = "";
            if (data == null || !data.cashierShiftActive) { message = "Смена не начата."; return false; }
            if (data.cashierPhase != 1) { message = "Сначала завершите текущую оплату."; return false; }

            for (int i = 0; i < Products.Length; i++)
            {
                if (data.cashierOrderCounts[i] != data.cashierCartCounts[i])
                {
                    RegisterMistake(data);
                    message = "Заказ не совпадает. Проверьте товары и количество.";
                    return false;
                }
            }

            data.cashierPhase = 2;
            message = "Заказ верный. Выберите способ оплаты.";
            return true;
        }

        public static bool PayByCard(GameData data, out string message)
        {
            message = "";
            if (data == null || !data.cashierShiftActive || data.cashierPhase != 2)
            {
                message = "Сначала проверьте заказ.";
                return false;
            }
            CompleteOrder(data);
            message = BuildOrderResult(data, "Оплата картой принята.");
            return true;
        }

        public static bool PayByCash(GameData data, int cashGiven, int changeGiven, out string message)
        {
            message = "";
            if (data == null || !data.cashierShiftActive || data.cashierPhase != 2)
            {
                message = "Сначала проверьте заказ.";
                return false;
            }

            int total = GetOrderTotal(data);
            if (cashGiven < total)
            {
                RegisterMistake(data);
                message = "Покупатель передал недостаточную сумму.";
                return false;
            }

            int expectedChange = cashGiven - total;
            if (changeGiven != expectedChange)
            {
                RegisterMistake(data);
                message = "Неверная сдача. Нужно выдать " + expectedChange + " ₽.";
                return false;
            }

            CompleteOrder(data);
            message = BuildOrderResult(data, "Наличные приняты, сдача верная.");
            return true;
        }

        public static int GetOrderTotal(GameData data)
        {
            if (data == null || data.cashierOrderCounts == null) return 0;
            int total = 0;
            for (int i = 0; i < Products.Length; i++)
                total += Products[i].price * data.cashierOrderCounts[i];
            return total;
        }

        public static int GetCartTotal(GameData data)
        {
            if (data == null || data.cashierCartCounts == null) return 0;
            int total = 0;
            for (int i = 0; i < Products.Length; i++)
                total += Products[i].price * data.cashierCartCounts[i];
            return total;
        }

        public static string BuildOrderText(GameData data, bool showCart)
        {
            if (data == null) return "Нет данных";
            int[] counts = showCart ? data.cashierCartCounts : data.cashierOrderCounts;
            StringBuilder builder = new StringBuilder();
            bool any = false;
            for (int i = 0; i < Products.Length; i++)
            {
                if (counts[i] <= 0) continue;
                any = true;
                builder.Append(Products[i].title).Append(" × ").Append(counts[i]);
                if (showCart) builder.Append(" — ").Append(Products[i].price * counts[i]).Append(" ₽");
                builder.Append('\n');
            }
            if (!any) builder.Append("Пока ничего нет.");
            return builder.ToString();
        }

        public static void AbandonShift(GameData data)
        {
            if (data == null) return;
            // Progress is kept. Closing the panel is not the same as abandoning the shift.
            if (data.cashierShiftActive) data.cashierPhase = data.cashierPhase == 2 ? 2 : 1;
        }

        private static void GenerateOrder(GameData data)
        {
            if (data.cashierOrderCounts == null || data.cashierOrderCounts.Length != Products.Length)
                data.cashierOrderCounts = new int[Products.Length];
            if (data.cashierCartCounts == null || data.cashierCartCounts.Length != Products.Length)
                data.cashierCartCounts = new int[Products.Length];
            Clear(data.cashierOrderCounts);
            Clear(data.cashierCartCounts);

            int lineCount = UnityEngine.Random.Range(2, 5);
            for (int i = 0; i < lineCount; i++)
            {
                int index = UnityEngine.Random.Range(0, Products.Length);
                data.cashierOrderCounts[index] = Mathf.Min(5, data.cashierOrderCounts[index] + UnityEngine.Random.Range(1, 3));
            }
            data.cashierPhase = 1;
        }

        private static void CompleteOrder(GameData data)
        {
            data.cashierOrdersCompleted++;
            data.cashierRating = Mathf.Clamp(data.cashierRating + 1, 0, 100);
            data.energy = Mathf.Clamp(data.energy - 2.2f, 0f, 100f);
            data.stress = Mathf.Clamp(data.stress + 0.8f, 0f, 100f);
            Clear(data.cashierCartCounts);

            if (data.cashierOrdersCompleted >= 5)
            {
                data.cashierShiftActive = false;
                data.cashierPhase = 0;
                if (!data.cashierShiftPaid)
                {
                    data.cashierShiftPaid = true;
                    data.completedShifts++;
                    data.money += 2000; // Fixed wage: never adjusted by difficulty or rating.
                    data.totalEarned += 2000;
                    data.energy = Mathf.Clamp(data.energy - 22f, 0f, 100f);
                    data.stress = Mathf.Clamp(data.stress + 13f, 0f, 100f);
                }
            }
            else
            {
                GenerateOrder(data);
            }
        }

        private static string BuildOrderResult(GameData data, string prefix)
        {
            if (!data.cashierShiftActive)
                return prefix + " Смена завершена. Начислено ровно 2 000 ₽ за смену.";
            return prefix + " Заказов выполнено: " + data.cashierOrdersCompleted + "/5.";
        }

        private static void RegisterMistake(GameData data)
        {
            data.cashierMistakes++;
            data.cashierRating = Mathf.Clamp(data.cashierRating - 3, 0, 100);
            data.stress = Mathf.Clamp(data.stress + 1.5f, 0f, 100f);
        }

        private static bool HasItems(int[] counts)
        {
            if (counts == null) return false;
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) return true;
            return false;
        }

        private static void Clear(int[] values)
        {
            if (values == null) return;
            Array.Clear(values, 0, values.Length);
        }
    }
}
