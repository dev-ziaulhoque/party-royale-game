using UnityEngine;

namespace PartyRoyale.UI
{
    public enum ScreenId { Home, Mode, Room, Match, Results, Shop, Pass, Friends, Settings }

    /// <summary>
    /// Base for the nine screens. Screens only display state and call services through <see cref="GameApp"/>;
    /// rules live in Core. Layout is created by each screen's static Build method (called by the editor builder).
    /// </summary>
    public abstract class UIScreen : MonoBehaviour
    {
        public abstract ScreenId Id { get; }
        /// <summary>Main screens show the bottom navigation.</summary>
        public virtual bool ShowsNav => false;

        protected GameApp App { get; private set; }
        public bool Visible => gameObject.activeSelf;

        public virtual void Init(GameApp app) => App = app;

        /// <summary>Called every time the screen becomes visible.</summary>
        public virtual void OnShow() { }
        public virtual void OnHide() { }

        /// <summary>Android back / Escape. Return false to let the manager go to Home.</summary>
        public virtual bool OnBack() => false;

        protected string L(string key) => App.Loc.Get(key);
        protected string L(string key, object a) => string.Format(App.Loc.Get(key), a);
    }
}
