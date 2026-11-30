using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PartyRoyale.UI
{
    /// <summary>
    /// Shows one screen at a time, keeps the bottom navigation in sync (visible only on the five main
    /// screens, hidden during a match) and handles Android back / Escape.
    /// </summary>
    public class ScreenManager : MonoBehaviour
    {
        public List<UIScreen> screens = new List<UIScreen>();
        public GameObject nav;
        public Button[] navButtons;
        public TextMeshProUGUI[] navLabels;
        public ScreenId[] navTargets = { ScreenId.Home, ScreenId.Shop, ScreenId.Pass, ScreenId.Friends, ScreenId.Settings };

        public UIScreen Current { get; private set; }
        GameApp app;

        public void Init(GameApp gameApp)
        {
            app = gameApp;
            foreach (var s in screens)
            {
                s.Init(app);
                s.gameObject.SetActive(false);
            }
            for (int i = 0; i < navButtons.Length; i++)
            {
                var target = navTargets[i];
                navButtons[i].onClick.AddListener(() => Show(target));
            }
        }

        public T Get<T>() where T : UIScreen
        {
            foreach (var s in screens) if (s is T t) return t;
            return null;
        }

        public void Show(ScreenId id)
        {
            UIScreen next = null;
            foreach (var s in screens) if (s.Id == id) next = s;
            if (next == null) { Debug.LogError("[PartyRoyale] No screen " + id); return; }
            if (Current != null && Current != next)
            {
                Current.OnHide();
                Current.gameObject.SetActive(false);
            }
            Current = next;
            next.gameObject.SetActive(true);
            nav.SetActive(next.ShowsNav);
            for (int i = 0; i < navButtons.Length; i++)
                UiKit.Style(navButtons[i], navLabels[i], navTargets[i] == id ? ButtonStyle.NavOn : ButtonStyle.Nav);
            next.OnShow();
        }

        public void Back()
        {
            if (Current == null) return;
            if (Current.OnBack()) return;
            if (Current.Id != ScreenId.Home) Show(ScreenId.Home);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) Back();
        }
    }
}
