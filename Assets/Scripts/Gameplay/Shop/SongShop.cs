using System;
using System.Collections.Generic;
using REmind.Charting;

namespace REmind.Gameplay.Shop
{
    public readonly struct ShopSongItem
    {
        public SongContent Song { get; }
        public long Price { get; }
        public bool Owned { get; }
        public bool CanAfford { get; }
        public bool CanBuy => !Owned && CanAfford;

        public ShopSongItem(SongContent song, long price, bool owned, bool canAfford)
        {
            Song = song;
            Price = price;
            Owned = owned;
            CanAfford = canAfford;
        }
    }

    /// <summary>
    /// What the shop lists: songs that need buying, priced in memory
    /// fragments. A hidden song stays out until the player has revealed it.
    /// </summary>
    public static class SongShop
    {
        public static List<ShopSongItem> Build(IReadOnlyList<SongContent> songs,
            Func<SongContent, SongAccessPolicy> access, Func<string, bool> owns,
            long balance)
        {
            if (songs == null) throw new ArgumentNullException(nameof(songs));
            if (access == null) throw new ArgumentNullException(nameof(access));
            if (owns == null) throw new ArgumentNullException(nameof(owns));
            var items = new List<ShopSongItem>();
            foreach (SongContent song in songs)
            {
                if (song == null || !song.RequiresPurchase) continue;
                SongAccessPolicy policy = access(song);
                if (!policy.IsVisible || policy.IsMasked) continue;
                items.Add(new ShopSongItem(song, song.PurchasePrice,
                    owns(song.MusicId), balance >= song.PurchasePrice));
            }
            return items;
        }
    }
}
