using GhostPalsSort.Presentation.Ui.Popups;

namespace GhostPalsSort.Tests.Fixtures.Popups
{
    public sealed class FakeCoveringPopup : Popup
    {
        public override bool HidesPreviousOnShow => true;
    }
}
