using System;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Shown before a level starts when the player has enough coins for something: three power-ups with their prices, the
    /// coin balance and a Start button. Buying only changes the saved counts; the level then picks them up as it starts.
    /// </summary>
    public sealed class ShopView : OverlayBase
    {
        private readonly TextMeshProUGUI[] ownedLabels = new TextMeshProUGUI[SaveData.PowerKinds];
        private readonly PressButton[] buyButtons = new PressButton[SaveData.PowerKinds];
        private TextMeshProUGUI coinLabel;
        private PressButton startButton;

        /// <summary>The player pressed Buy on a power-up (0 = Undo, 1 = Shuffle, 2 = Wand).</summary>
        public event Action<int> BuyClicked;

        public event Action StartClicked;

        /// <summary>The player gave up on playing and pressed the X (back to the menu).</summary>
        public event Action CloseClicked;

        public static ShopView Create(RectTransform parent)
        {
            var view = CreateRoot<ShopView>(parent, "ShopOverlay", new Vector2(840f, 1200f), 0.55f);
            var panel = view.Panel;

            var ribbon = UiKit.Ribbon(panel, "Ribbon", new Vector2(700f, 168f), Palette.Blue, "Power-ups", 84f);
            ribbon.anchoredPosition = new Vector2(0f, 640f);

            var caption = UiKit.Label(panel, "Caption", "Get ready!", 50f, Palette.Forest, Palette.Forest, 0f, false);
            UiKit.Place(caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(380f, 70f), new Vector2(0f, 440f));

            // The coin balance on a dark capsule, like the star count on the level screen.
            var plate = UiKit.SlicedArt(panel, "BalancePlate", UiSprites.Capsule, 100f, new Color(0.05f, 0.27f, 0.22f, 0.92f));
            UiKit.Place(plate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(380f, 100f), new Vector2(0f, 335f));
            var coin = GameIcons.Coin(plate.rectTransform, "Coin", 76f);
            UiKit.Place(coin, new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), new Vector2(-125f, 0f));
            view.coinLabel = UiKit.Label(plate.rectTransform, "Balance", "0", 66f, Palette.Cream, Palette.ForestDark, 0.2f, true, true);
            UiKit.Place(view.coinLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(230f, 90f), new Vector2(40f, 0f));
            view.coinLabel.gameObject.AddComponent<CurvedText>();

            var names = new[] { "Undo", "Shuffle", "Wand" };
            var icons = new[] { UiSprites.Undo, UiSprites.Shuffle, UiSprites.Wand };
            var plateColours = new[] { Palette.Blue, Palette.Orange, Palette.Purple };
            for (var i = 0; i < SaveData.PowerKinds; i++)
            {
                var kind = i;
                var y = 175f - i * 200f;

                var rowBack = UiKit.SlicedArt(panel, "Row" + i, UiSprites.Capsule, 160f, new Color(0.93f, 0.86f, 0.7f, 0.65f));
                UiKit.Place(rowBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760f, 160f), new Vector2(0f, y));

                var disc = UiKit.Img(rowBack.rectTransform, "Disc", UiSprites.Circle, Palette.Darken(plateColours[i], 0.25f), 1f, false);
                UiKit.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(124f, 124f), new Vector2(-300f, 0f));
                var icon = UiKit.Img(disc.rectTransform, "Icon", icons[i], Palette.Cream, 1f, false);
                icon.preserveAspect = true;
                UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(84f, 84f), Vector2.zero);

                var nameLabel = UiKit.Label(rowBack.rectTransform, "Name", names[i], 62f, Palette.Cream, Palette.ForestDark, 0.22f, true, true);
                nameLabel.alignment = TextAlignmentOptions.Left;
                UiKit.Place(nameLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, 74f), new Vector2(-55f, 26f));
                view.ownedLabels[i] = UiKit.Label(rowBack.rectTransform, "Owned", "You have 0", 40f, Palette.Forest, Palette.Forest, 0f, false);
                view.ownedLabels[i].alignment = TextAlignmentOptions.Left;
                UiKit.Place(view.ownedLabels[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, 56f), new Vector2(-55f, -34f));

                var buy = UiKit.Button(rowBack.rectTransform, "Buy" + i, new Vector2(250f, 116f), Palette.MintDark, CoinSettings.PriceOf(i).ToString(), 62f, null, false, true);
                UiKit.Place(buy.Root, new Vector2(0.5f, 0.5f), new Vector2(250f, 116f), new Vector2(255f, 0f));
                var buyCoin = GameIcons.Coin(buy.Root, "Coin", 58f);
                UiKit.Place(buyCoin, new Vector2(0.5f, 0.5f), new Vector2(58f, 58f), new Vector2(-82f, 4f));
                buy.Clicked += () => view.BuyClicked?.Invoke(kind);
                view.buyButtons[i] = buy;
            }

            view.startButton = UiKit.Button(panel, "Start", new Vector2(600f, 150f), Palette.Orange, "Start", 88f, UiSprites.Play, false, true);
            UiKit.Place(view.startButton.Root, new Vector2(0.5f, 0.5f), new Vector2(600f, 150f), new Vector2(0f, -470f));
            view.startButton.Clicked += () => view.StartClicked?.Invoke();

            var closeButton = PageKit.RoundIconButton(panel, "Close", new Vector2(0.5f, 0.5f), new Vector2(382f, 668f), 100f, PageKit.CloseIcon);
            closeButton.Clicked += () => view.CloseClicked?.Invoke();
            return view;
        }

        public void Show(int coins, int[] owned)
        {
            Refresh(coins, owned);
            Open();
        }

        /// <summary>Updates the balance, the counts and which Buy buttons can be pressed.</summary>
        public void Refresh(int coins, int[] owned)
        {
            coinLabel.SetText("{0}", coins);
            for (var i = 0; i < SaveData.PowerKinds; i++)
            {
                ownedLabels[i].SetText("You have " + (owned != null && i < owned.Length ? owned[i] : 0));
                buyButtons[i].Interactable = coins >= CoinSettings.PriceOf(i);
            }
        }
    }
}
