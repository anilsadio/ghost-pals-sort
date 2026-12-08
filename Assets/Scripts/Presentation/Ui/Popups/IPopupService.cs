namespace GhostPalsSort.Presentation.Ui.Popups
{
    public interface IPopupService
    {
        Popup Top { get; }

        bool HasOpenPopup { get; }

        T Show<T>(float delay = 0f) where T : Popup;

        void Close(Popup popup);

        void Close<T>() where T : Popup;

        void CloseTop();

        void CloseAll();

        bool IsOpen<T>() where T : Popup;
    }
}
