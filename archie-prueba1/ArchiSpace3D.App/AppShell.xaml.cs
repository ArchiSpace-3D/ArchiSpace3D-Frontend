using ArchiSpace3D.Views;

namespace ArchiSpace3D
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
        }

        protected override bool OnBackButtonPressed()
        {
            if (CurrentPage?.Navigation.ModalStack.Count > 0 || CurrentPage?.Navigation.NavigationStack.Count > 1)
                return base.OnBackButtonPressed();

            if (CurrentPage is not DashboardPage)
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    try { await GoToAsync("//DashboardPage"); } catch { }
                });
                return true;
            }

            return base.OnBackButtonPressed();
        }
    }
}

