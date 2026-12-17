using ShopProject.Pages;
﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ShopProject.Windows
{
    public partial class ShopWindow : Window
    {
        private readonly string currentRole;

        public ShopWindow(string role, string fullName)
        {
            InitializeComponent();

            currentRole = role;

            TxtFullName.Text = fullName;
            TxtRole.Text = role;

            ConfigureMenu();

            MainFrame.Navigate(new ProductsPage(currentRole));
        }

        private void ConfigureMenu()
        {
            if (currentRole == "Администратор" ||
                currentRole == "Менеджер")
            {
                BtnOrders.Visibility = Visibility.Visible;
            }
            else
            {
                BtnOrders.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnProducts_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ProductsPage(currentRole));
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            if (currentRole == "Администратор" ||
                currentRole == "Менеджер")
            {
                MainFrame.Navigate(new OrdersPage(currentRole));
            }
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            MainWindow window = new MainWindow();

            window.Show();

            Close();
        }
    }
}
