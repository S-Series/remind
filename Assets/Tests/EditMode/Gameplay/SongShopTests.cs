using System;
using System.Collections.Generic;
using NUnit.Framework;
using REmind.Charting;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Shop;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Tests
{
    public sealed class SongShopTests
    {
        private static SongContent Song(string id, string extra) =>
            SongContentCodec.Parse("{\"format\":\"REmindSong\",\"formatVersion\":1," +
                "\"musicId\":\"" + id + "\",\"title\":\"Title " + id +
                "\",\"artist\":\"A\",\"previewStartMs\":0," +
                "\"previewDurationMs\":15000" + extra + "}");

        private const string Regular = LocalPlayerDataStore.RegularCurrencyItemId;
        private const string Paid = LocalPlayerDataStore.PaidCurrencyItemId;

        // "dear" costs 9 paid; every other song costs 5 paid.
        private static ProductPrice PriceOf(SongContent song) =>
            ProductPrice.Single(Paid, song.MusicId == "dear" ? 9 : 5);

        [Test]
        public void PriceDescribesSingleAllAndAnyCombinations()
        {
            string Name(string id) => id == Regular ? "일반" : "유료";
            var both = new[] { new PriceCost(Regular, 1000), new PriceCost(Paid, 300) };

            Assert.AreEqual("유료 300", ProductPrice.Single(Paid, 300).Describe(Name));
            Assert.AreEqual("일반 1,000 + 유료 300",
                ProductPrice.AllOf(both).Describe(Name));
            Assert.AreEqual("일반 1,000 또는 유료 300",
                ProductPrice.AnyOf(both).Describe(Name));
            Assert.IsTrue(new ProductPrice().IsEmpty);
        }

        [Test]
        public void ListsOnlyRevealedPurchaseSongsWithAffordability()
        {
            var songs = new[]
            {
                Song("free", string.Empty),
                Song("paid", ",\"requiresPurchase\":true"),
                Song("dear", ",\"requiresPurchase\":true"),
                Song("owned", ",\"requiresPurchase\":true"),
                Song("secret", ",\"requiresPurchase\":true,\"hiddenType\":\"Masked\"")
            };

            List<ShopSongItem> items = SongShop.Build(songs,
                song => new SongAccessPolicy(song, song.MusicId == "owned", false),
                id => id == "owned", PriceOf, id => id == Paid ? 5 : 0);

            Assert.AreEqual(3, items.Count, "Free and unrevealed songs are not sold.");
            Assert.AreEqual("paid", items[0].Song.MusicId);
            Assert.AreEqual(5, items[0].Price.Costs[0].amount);
            Assert.IsTrue(items[0].CanBuy);
            Assert.AreEqual(9, items[1].Price.Costs[0].amount);
            Assert.IsFalse(items[1].CanBuy, "5 cannot pay 9.");
            Assert.IsTrue(items[2].Owned);
            Assert.IsFalse(items[2].CanBuy);
        }

        [Test]
        public void BuyingAsksFirstAndCancelIsTheDefault()
        {
            var root = new GameObject("Shop Test", typeof(RectTransform));
            try
            {
                var canvas = root.AddComponent<Canvas>();
                var navigation = root.AddComponent<MenuNavigationController>();
                var home = new GameObject("Home").AddComponent<NavigationScope>();
                home.transform.SetParent(root.transform, false);
                navigation.ShowRoot(home);
                ShopOverlayController shop = UnityEngine.Object.Instantiate(
                    AssetDatabase.LoadAssetAtPath<ShopOverlayController>(
                        "Assets/Prefabs/UI/ShopOverlay.prefab"), canvas.transform);
                SongContent paid = Song("paid", ",\"requiresPurchase\":true");
                SongContent dear = Song("dear",
                    ",\"requiresPurchase\":true");
                long balance = 7;
                var owned = new HashSet<string>();
                string failure = "save failed";
                int closed = 0;
                List<ShopSongItem> Items() => SongShop.Build(new[] { paid, dear },
                    song => new SongAccessPolicy(song, owned.Contains(song.MusicId), false),
                    owned.Contains, PriceOf, id => id == Paid ? balance : 0);
                string Buy(SongContent song)
                {
                    if (failure != null) return failure;
                    balance -= PriceOf(song).Costs[0].amount;
                    owned.Add(song.MusicId);
                    return null;
                }
                Button Find(string objectName)
                {
                    foreach (Button button in shop.GetComponentsInChildren<Button>(true))
                        if (button.name == objectName) return button;
                    Assert.Fail("Missing button: " + objectName);
                    return null;
                }
                string Status() => shop.transform.Find("List/Detail/Status")
                    .GetComponent<TMP_Text>().text;

                Assert.IsTrue(shop.Open(navigation, Items, () => balance.ToString(),
                    price => price.Describe(id => id), Buy, "dear",
                    () => closed++));
                Assert.AreEqual("Shop Row 1", shop.ListScope.FirstAvailableNode.name,
                    "The requested song is selected first.");

                // Too expensive: no confirmation, nothing bought.
                Find("Shop Row 1").onClick.Invoke();
                Assert.IsFalse(shop.IsConfirming);
                StringAssert.Contains("부족", Status());

                Find("Shop Row 0").onClick.Invoke();
                Assert.IsTrue(shop.IsConfirming);
                Assert.AreSame(shop.ConfirmScope, navigation.ActiveScope);
                Assert.AreEqual("Cancel", shop.ConfirmScope.FirstAvailableNode.name);
                shop.ConfirmScope.InvokeCancel();
                Assert.IsFalse(shop.IsConfirming);
                Assert.AreEqual(0, owned.Count);

                // A failed save reports and charges nothing.
                Find("Shop Row 0").onClick.Invoke();
                Find("Buy").onClick.Invoke();
                Assert.AreEqual("save failed", Status());
                Assert.AreEqual(7, balance);

                failure = null;
                Find("Shop Row 0").onClick.Invoke();
                Find("Buy").onClick.Invoke();
                Assert.AreEqual(2, balance);
                CollectionAssert.Contains(owned, "paid");
                Assert.AreSame(shop.ListScope, navigation.ActiveScope);

                // Owned now: choosing it again does not ask.
                Find("Shop Row 0").onClick.Invoke();
                Assert.IsFalse(shop.IsConfirming);

                shop.ListScope.InvokeCancel();
                Assert.IsFalse(shop.IsOpen);
                Assert.AreSame(home, navigation.ActiveScope);
                Assert.AreEqual(1, closed);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
