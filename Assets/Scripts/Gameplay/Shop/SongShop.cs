using System;
using System.Collections.Generic;
using REmind.Charting;

namespace REmind.Gameplay.Shop
{
    public readonly struct ShopSongItem
    {
        public SongContent Song { get; }
        public ProductPrice Price { get; }
        public bool Owned { get; }
        public bool CanAfford { get; }
        public bool CanBuy => !Owned && CanAfford;

        public ShopSongItem(SongContent song, ProductPrice price, bool owned,
            bool canAfford)
        {
            Song = song;
            Price = price;
            Owned = owned;
            CanAfford = canAfford;
        }
    }

    /// <summary>
    /// What the shop lists: songs that need buying and have a price. A hidden
    /// song stays out until the player has revealed it.
    /// </summary>
    public static class SongShop
    {
        /// <param name="priceOf">Null or an empty price keeps the song out of the shop.</param>
        public static List<ShopSongItem> Build(IReadOnlyList<SongContent> songs,
            Func<SongContent, SongAccessPolicy> access, Func<string, bool> owns,
            Func<SongContent, ProductPrice> priceOf, Func<string, long> balance)
        {
            if (songs == null) throw new ArgumentNullException(nameof(songs));
            if (access == null) throw new ArgumentNullException(nameof(access));
            if (owns == null) throw new ArgumentNullException(nameof(owns));
            if (priceOf == null) throw new ArgumentNullException(nameof(priceOf));
            if (balance == null) throw new ArgumentNullException(nameof(balance));
            var items = new List<ShopSongItem>();
            foreach (SongContent song in songs)
            {
                if (song == null || !song.RequiresPurchase) continue;
                SongAccessPolicy policy = access(song);
                if (!policy.IsVisible || policy.IsMasked) continue;
                ProductPrice price = priceOf(song);
                if (price == null || price.IsEmpty) continue;
                items.Add(new ShopSongItem(song, price, owns(song.MusicId),
                    price.ResolvePayment(balance) != null));
            }
            return items;
        }
    }
}
