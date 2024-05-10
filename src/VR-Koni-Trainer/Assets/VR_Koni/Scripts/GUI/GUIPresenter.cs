namespace VR_Koni.GUI
{
    /// GUIPresenter currently doesn't differ from BaseMenu functionality wise
    public abstract class GUIPresenter : FadingMenu
    {
        public void ShowPresenter() => ShowMenu();

        public void HidePresenter(bool force = false) => HideMenu(force);
    }
}
