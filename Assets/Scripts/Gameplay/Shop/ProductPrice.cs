using System;
using System.Collections.Generic;
using UnityEngine;

namespace REmind.Gameplay.Shop
{
    public enum PriceMode
    {
        /// <summary>Every cost is paid together (AND). A single cost is this mode too.</summary>
        All = 0,
        /// <summary>One of the costs is paid (OR).</summary>
        Any = 1
    }

    [Serializable]
    public struct PriceCost
    {
        public string currencyItemId;
        public long amount;

        public PriceCost(string currencyItemId, long amount)
        {
            this.currencyItemId = currencyItemId;
            this.amount = amount;
        }
    }

    /// <summary>
    /// What a product (song, character) costs: one currency, several
    /// together, or a choice of one. No costs means it cannot be bought.
    /// Memory fragments are never spent, so they cannot be a cost.
    /// </summary>
    [Serializable]
    public sealed class ProductPrice
    {
        [SerializeField] private PriceMode mode;
        [SerializeField] private PriceCost[] costs = Array.Empty<PriceCost>();

        public PriceMode Mode => mode;
        public IReadOnlyList<PriceCost> Costs => costs ?? Array.Empty<PriceCost>();
        public bool IsEmpty => Costs.Count == 0;

        public static ProductPrice Single(string currencyItemId, long amount) =>
            AllOf(new PriceCost(currencyItemId, amount));

        public static ProductPrice AllOf(params PriceCost[] costs) =>
            new ProductPrice { mode = PriceMode.All, costs = costs };

        public static ProductPrice AnyOf(params PriceCost[] costs) =>
            new ProductPrice { mode = PriceMode.Any, costs = costs };

        public void Validate()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (PriceCost cost in Costs)
            {
                if (string.IsNullOrWhiteSpace(cost.currencyItemId) || cost.amount <= 0)
                    throw new InvalidOperationException(
                        "A price cost needs a currency and an amount of 1 or more.");
                if (cost.currencyItemId == LocalPlayerDataStore.MemoryFragmentItemId)
                    throw new InvalidOperationException(
                        "Memory fragments cannot be spent.");
                if (!ids.Add(cost.currencyItemId))
                    throw new InvalidOperationException(
                        "A price lists the same currency twice.");
            }
        }

        /// <summary>
        /// The costs this balance would pay, or null when it cannot pay.
        /// An Any price is paid with the first listed cost the balance covers.
        /// </summary>
        public IReadOnlyList<PriceCost> ResolvePayment(Func<string, long> balance)
        {
            if (balance == null) throw new ArgumentNullException(nameof(balance));
            Validate();
            if (IsEmpty) return null;
            if (mode == PriceMode.Any)
            {
                foreach (PriceCost cost in Costs)
                    if (balance(cost.currencyItemId) >= cost.amount)
                        return new[] { cost };
                return null;
            }
            foreach (PriceCost cost in Costs)
                if (balance(cost.currencyItemId) < cost.amount) return null;
            return Costs;
        }

        /// <summary>Such as "A 1 + B 1" (All) or "A 1 또는 B 1" (Any).</summary>
        public string Describe(Func<string, string> currencyName)
        {
            if (currencyName == null) throw new ArgumentNullException(nameof(currencyName));
            var parts = new List<string>();
            foreach (PriceCost cost in Costs)
                parts.Add(currencyName(cost.currencyItemId) + " " +
                    cost.amount.ToString("N0"));
            return string.Join(mode == PriceMode.Any ? " 또는 " : " + ", parts);
        }
    }
}
