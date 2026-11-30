using PartyRoyale.Backend;
using PartyRoyale.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static PartyRoyale.UI.UiKit;

namespace PartyRoyale.UI
{
    /// <summary>Shop: tabs Skins / Trails / Gems. Tap an item to buy (auto-equips) or equip. Gem packs wait for Phase 7 billing.</summary>
    public class ShopScreen : UIScreen
    {
        public TextMeshProUGUI title, coinsText, gemsText, message;
        public Button[] tabs;
        public TextMeshProUGUI[] tabLabels;
        public RectTransform grid;

        enum Tab { Skins, Trails, Offers, Gems }
        Tab tab = Tab.Skins;

        public override ScreenId Id => ScreenId.Shop;
        public override bool ShowsNav => true;

        public override void Init(GameApp app)
        {
            base.Init(app);
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = (Tab)i;
                tabs[i].onClick.AddListener(() => { tab = t; message.text = ""; Refresh(); });
            }
            App.ServicesChanged += () => { if (Visible) Refresh(); };
            App.Local.Changed += () => { if (Visible) Refresh(); };
        }

        public override void OnShow()
        {
            message.text = L("shop.tap");
            Refresh();
        }

        void Refresh()
        {
            title.text = L("shop");
            coinsText.text = App.Eco.Coins.ToString();
            gemsText.text = App.Eco.Gems.ToString();
            string[] keys = { "shop.skins", "shop.trails", "shop.offers", "shop.gems" };
            for (int i = 0; i < tabs.Length; i++)
            {
                tabLabels[i].text = L(keys[i]);
                Style(tabs[i], tabLabels[i], (int)tab == i ? ButtonStyle.TabOn : ButtonStyle.Tab);
            }

            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            if (tab == Tab.Gems) { BuildGems(); return; }
            if (tab == Tab.Offers) { BuildOffers(); return; }

            var kind = tab == Tab.Skins ? CosmeticKind.Skin : CosmeticKind.Trail;
            string equipped = kind == CosmeticKind.Skin ? App.Eco.EquippedSkin : App.Eco.EquippedTrail;
            foreach (var item in App.configs.economy.Catalog(kind))
            {
                bool owned = App.Eco.Owns(kind, item.id);
                string status = item.id == equipped ? L("shop.equipped") : owned ? L("shop.owned") : L("shop.price", item.price);
                ColorUtility.TryParseHtmlString(item.colorHex, out var col);
                Cell(item.displayName, status, col, item.id == equipped, out var b);
                var it = item;
                b.onClick.AddListener(() => Tap(kind, it));
            }
        }

        void BuildGems()
        {
            foreach (var p in App.Iap.Products)
            {
                string name = p.PremiumPass ? L("shop.premiumPass") : L("shop.gemPack", p.Gems);
                string status = App.Iap.StoreConnected && p.Available ? p.Price : L("shop.soon");
                Cell(name, status, p.PremiumPass ? T.gold : T.sky, false, out var b);
                b.interactable = App.Iap.StoreConnected && p.Available;
                var product = p;
                b.onClick.AddListener(() => Purchase(product));
            }
            message.text = App.Iap.StoreConnected ? L("shop.gemsHint") : L("shop.gemsSoon");
        }

        async void Purchase(IapProductInfo p)
        {
            var r = await App.Iap.PurchaseAsync(p.Id);
            if (r.Success)
            {
                App.Analytics.Log(AnalyticsEvents.Purchase, ("product", p.Id));
                App.Toast(L("shop.purchased"));
            }
            else message.text = L("shop.purchaseFailed");
            Refresh();
        }

        void BuildOffers()
        {
            foreach (var bundle in App.configs.economy.bundles)
            {
                bool owned = App.Eco.OwnsBundle(bundle.id);
                bool open = App.Eco.BundleAvailable(bundle.id);
                string status = owned ? L("shop.owned") : open ? L("shop.price", bundle.price) : L("shop.ended");
                Cell(L(bundle.titleKey), status, T.jade, false, out var b);
                b.interactable = open;
                var def = bundle;
                b.onClick.AddListener(() => BuyBundle(def));
            }
            bool canSpin = App.Eco.AdsRemainingToday > 0;
            Cell(L("shop.spin"), canSpin ? L("shop.spinSub") : L("home.adNone"), T.gold, false, out var spin);
            spin.interactable = canSpin;
            spin.onClick.AddListener(Spin);
            message.text = L("shop.offersHint");
        }

        async void BuyBundle(BundleDef bundle)
        {
            var r = await App.Eco.BuyBundle(bundle.id);
            if (r.Ok) { App.Analytics.Log(AnalyticsEvents.ShopBuy, ("item", bundle.id)); message.text = L("shop.bundleBought"); }
            else message.text = r.Result == EconomyResult.NotEnoughCoins ? L("shop.noCoins") : r.Result.ToString();
        }

        async void Spin()
        {
            if (!await App.WatchRewardedAsync("spin")) return;
            var r = await App.Eco.Spin();
            if (!r.Ok) { message.text = L("toast.adCap"); return; }
            message.text = L("shop.spinWon", RewardText(r.Granted));
            App.Toast(message.text);
        }

        string RewardText(Reward g)
        {
            if (g == null) return "";
            switch (g.kind)
            {
                case RewardKind.Coins: return L("reward.coins", g.amount);
                case RewardKind.Gems: return L("reward.gems", g.amount);
                case RewardKind.Skin: return L("reward.skin", App.configs.economy.Find(CosmeticKind.Skin, g.itemId)?.displayName ?? g.itemId);
                default: return L("reward.trail", App.configs.economy.Find(CosmeticKind.Trail, g.itemId)?.displayName ?? g.itemId);
            }
        }

        async void Tap(CosmeticKind kind, CosmeticDef item)
        {
            if (App.Eco.Owns(kind, item.id))
            {
                var r = await App.Eco.Equip(kind, item.id);
                if (r.Ok) message.text = L("shop.equippedMsg", item.displayName);
            }
            else
            {
                var r = await App.Eco.Buy(kind, item.id);
                if (r.Ok) App.Analytics.Log(AnalyticsEvents.ShopBuy, ("item", item.id));
                message.text = r.Ok ? L("shop.bought", item.displayName)
                    : r.Result == EconomyResult.NotEnoughCoins ? L("shop.noCoins") : r.Result.ToString();
            }
        }

        Image Cell(string name, string status, Color dot, bool selected, out Button b)
        {
            b = Btn(grid, "", selected ? ButtonStyle.Gold : ButtonStyle.Normal, out var lbl);
            Object.Destroy(lbl.gameObject);
            var img = (Image)b.targetGraphic;
            if (!selected) img.color = T.card;
            V(b, 4f, 10f, TextAnchor.MiddleCenter).childForceExpandWidth = false;
            var d = Circle(b.transform, "Dot", dot, 40f);
            Txt(b.transform, name, 15f, selected ? T.goldInk : T.ink, TextAlignmentOptions.Center, true);
            Txt(b.transform, status, 12f, selected ? T.goldInk : T.muted, TextAlignmentOptions.Center);
            b.name = name;
            return img;
        }

        public static ShopScreen Build(Transform parent)
        {
            var root = ScreenBuild.Root<ShopScreen>(parent, "Shop", true, out var s);
            var body = ScreenBuild.Body(root);
            s.title = ScreenBuild.Header(body, "Shop", false, out _, out var right);
            s.coinsText = Currency(right, false);
            s.gemsText = Currency(right, true);
            var tabsRow = ScreenBuild.Row(body, "Tabs", 6f, 44f);
            s.tabs = new Button[4];
            s.tabLabels = new TextMeshProUGUI[4];
            string[] names = { "Skins", "Trails", "Offers", "Gems" };
            for (int i = 0; i < 4; i++) s.tabs[i] = Btn(tabsRow, names[i], ButtonStyle.Tab, out s.tabLabels[i]);
            s.grid = Node(body, "Grid");
            var g = s.grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(160f * Px, 110f * Px);
            g.spacing = new Vector2(8f * Px, 8f * Px);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            g.childAlignment = TextAnchor.UpperCenter;
            s.message = ScreenBuild.Message(body);
            return s;
        }
    }
}
