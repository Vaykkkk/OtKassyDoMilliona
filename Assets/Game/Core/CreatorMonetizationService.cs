using System;
using UnityEngine;

namespace OtKassy.Game
{
    public static class CreatorMonetizationService
    {
        /// <summary>Fixed game rule: every complete 100 views pay exactly 1 ruble.</summary>
        public static int CalculatePayout(long views)
        {
            if (views <= 0) return 0;
            long payout = views / 100L;
            return payout > int.MaxValue ? int.MaxValue : (int)payout;
        }

        /// <summary>
        /// Pays only the newly crossed 100-view thresholds across the whole channel.
        /// Example: 99 existing views + 1 new view pays 1 RUB.
        /// </summary>
        public static int CalculatePayoutForNewViews(long viewsBefore, long newViews)
        {
            if (newViews <= 0) return 0;
            viewsBefore = Math.Max(0L, viewsBefore);
            long viewsAfter = viewsBefore > long.MaxValue - newViews ? long.MaxValue : viewsBefore + newViews;
            int before = CalculatePayout(viewsBefore);
            int after = CalculatePayout(viewsAfter);
            return Mathf.Max(0, after - before);
        }

        public static int CalculateNewFollowers(int views)
        {
            return Mathf.Max(0, views / 70);
        }
    }
}
