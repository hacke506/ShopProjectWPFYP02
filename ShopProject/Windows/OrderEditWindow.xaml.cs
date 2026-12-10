using System;
using System.Linq;
using System.Windows;

namespace ShopProject.Windows
{
    public partial class OrderEditWindow : Window
    {
        private readonly Orders _editingOrder;

        public OrderEditWindow(Orders order)
        {
            InitializeComponent();
            _editingOrder = order;

            using (var db = new BicycleShopDBEntities1())
            {
                ProductBox.ItemsSource = db.Products.ToList();
                StatusBox.ItemsSource = db.OrderStatuses.ToList();
                PickupBox.ItemsSource = db.PickupPoints.ToList();
            }

            if (_editingOrder == null)
            {
                this.Title = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
            }
            else
            {
                this.Title = $"Редактирование заказа №{_editingOrder.OrderID}";
                ProductLabel.Visibility = Visibility.Collapsed;
                ProductBox.Visibility = Visibility.Collapsed;
                StatusBox.SelectedValue = _editingOrder.StatusID;
                PickupBox.SelectedValue = _editingOrder.PickupPointID;
                OrderDatePicker.SelectedDate = _editingOrder.OrderDate;
                DeliveryDatePicker.SelectedDate = _editingOrder.DeliveryDate;
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (StatusBox.SelectedValue == null || PickupBox.SelectedValue == null ||
                OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните все поля заказа!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var db = new BicycleShopDBEntities1())
            {
                if (_editingOrder == null)
                {
                    if (ProductBox.SelectedValue == null)
                    {
                        MessageBox.Show("Выберите товар для заказа!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var newOrder = new Orders
                    {
                        OrderDate = OrderDatePicker.SelectedDate.Value,
                        DeliveryDate = DeliveryDatePicker.SelectedDate.Value,
                        PickupPointID = (int)PickupBox.SelectedValue,
                        StatusID = (int)StatusBox.SelectedValue,
                        UserID = MainWindow.CurrentUser.UserID,
                        PickupCode = new Random().Next(911, 999)
                    };
                    db.Orders.Add(newOrder);
                    db.SaveChanges();

                    db.OrderItems.Add(new OrderItems
                    {
                        OrderID = newOrder.OrderID,
                        ProductArticle = ProductBox.SelectedValue.ToString(),
                        ProductCount = 1
                    });
                }
                else
                {
                    var order = db.Orders.Find(_editingOrder.OrderID);
                    if (order != null)
                    {
                        order.StatusID = (int)StatusBox.SelectedValue;
                        order.PickupPointID = (int)PickupBox.SelectedValue;
                        order.OrderDate = OrderDatePicker.SelectedDate.Value;
                        order.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;
                    }
                }
                db.SaveChanges();
            }

            this.DialogResult = true;
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}
