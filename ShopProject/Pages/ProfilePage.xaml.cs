using System.Windows.Controls;

namespace ShopProject
{
    public partial class ProfilePage : Page
    {
        public ProfilePage(string fullName, string role, string login)
        {
            InitializeComponent();
            TxtName.Text = fullName;
            TxtRole.Text = role;
            TxtLogin.Text = login;
        }
    }
}
