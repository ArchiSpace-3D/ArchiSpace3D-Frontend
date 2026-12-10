using ArchiSpace3D.Views.Architect;

namespace ArchiSpace3D
{
    public partial class ArchitectShell : Shell
    {
        public ArchitectShell()
        {
            InitializeComponent();
        }

        protected override bool OnBackButtonPressed()
        {
            if (CurrentPage?.Navigation.ModalStack.Count > 0 || CurrentPage?.Navigation.NavigationStack.Count > 1)
                return base.OnBackButtonPressed();

            if (CurrentPage is not ArchitectDashboardPage)
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    try { await GoToAsync("//ArchitectDashboardPage"); } catch { }
                });
                return true;
            }

            return base.OnBackButtonPressed();
        }
    }
}
