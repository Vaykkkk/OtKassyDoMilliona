#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OtKassy.Game.Editor
{
    public static class GameRuleSelfTest
    {
        [MenuItem("Tools/От кассы до миллиона/Тестировать базовые правила", priority = 21)]
        public static void Run()
        {
            List<string> failures = new List<string>();

            // Fixed TikTok monetization: integer complete hundreds only.
            if (CreatorMonetizationService.CalculatePayout(0) != 0) failures.Add("0 просмотров должны давать 0 ₽.");
            if (CreatorMonetizationService.CalculatePayout(99) != 0) failures.Add("99 просмотров должны давать 0 ₽.");
            if (CreatorMonetizationService.CalculatePayout(100) != 1) failures.Add("100 просмотров должны давать 1 ₽.");
            if (CreatorMonetizationService.CalculatePayout(1000) != 10) failures.Add("1 000 просмотров должны давать 10 ₽.");
            if (CreatorMonetizationService.CalculatePayout(1000000) != 10000) failures.Add("1 000 000 просмотров должны давать 10 000 ₽.");
            if (CreatorMonetizationService.CalculatePayoutForNewViews(99, 1) != 1) failures.Add("Переход с 99 на 100 суммарных просмотров должен дать 1 ₽.");
            if (CreatorMonetizationService.CalculatePayoutForNewViews(99, 100) != 1) failures.Add("Переход со 99 на 199 суммарных просмотров должен дать 1 ₽.");
            if (CreatorMonetizationService.CalculatePayoutForNewViews(150, 50) != 1) failures.Add("Переход со 150 на 200 просмотров должен дать ещё 1 ₽.");

            // Exact cat event distribution across all 100 equally likely rolls.
            int disturbed = 0, calm = 0, neutral = 0;
            for (int roll = 0; roll < 100; roll++)
            {
                CatSleepOutcome result = PetSleepEventService.GetCatOutcome(roll);
                if (result == CatSleepOutcome.Disturbed) disturbed++;
                else if (result == CatSleepOutcome.Calm) calm++;
                else neutral++;
            }
            if (disturbed != 30 || calm != 30 || neutral != 40)
                failures.Add("Вероятности влияния кота должны быть 30/30/40, получено " + disturbed + "/" + calm + "/" + neutral + ".");

            // Simulate five correct card orders; one shift must pay exactly 2,000 ₽ once.
            GameData cashierData = new GameData { money = 0 };
            for (int i = 0; i < 5; i++)
            {
                CashierService.StartOrResume(cashierData);
                for (int p = 0; p < cashierData.cashierOrderCounts.Length; p++)
                    cashierData.cashierCartCounts[p] = cashierData.cashierOrderCounts[p];
                string message;
                if (!CashierService.ConfirmCart(cashierData, out message))
                {
                    failures.Add("Не удалось подтвердить корректный тестовый заказ: " + message);
                    break;
                }
                if (!CashierService.PayByCard(cashierData, out message))
                {
                    failures.Add("Не удалось завершить оплату тестового заказа: " + message);
                    break;
                }
            }
            if (cashierData.money != 2000) failures.Add("За пять заказов должно быть начислено ровно 2 000 ₽, получено " + cashierData.money + " ₽.");
            if (cashierData.completedShifts != 1) failures.Add("За тест должно быть завершено ровно 1 смена.");
            if (cashierData.cashierShiftActive) failures.Add("После пятого заказа смена должна закрыться.");

            string report = "Базовые игровые правила v0.4.2\n" +
                            "TikTok: проверено (включая накопительные пороги)\n" +
                            "Вероятности кота: " + disturbed + "/" + calm + "/" + neutral + "\n" +
                            "Касса: " + cashierData.money + " ₽ за " + cashierData.completedShifts + " смену\n" +
                            "Ошибок: " + failures.Count;
            if (failures.Count == 0)
            {
                Debug.Log("[От кассы до миллиона] " + report);
                EditorUtility.DisplayDialog("Базовые правила проверены", report + "\n\nВсе тесты пройдены.", "Понятно");
            }
            else
            {
                for (int i = 0; i < failures.Count; i++) Debug.LogError("[От кассы до миллиона] " + failures[i]);
                Debug.LogError(report);
                EditorUtility.DisplayDialog("Есть ошибки игровых правил", report + "\n\nПодробности находятся в Console.", "Понятно");
            }
        }
    }
}
#endif
