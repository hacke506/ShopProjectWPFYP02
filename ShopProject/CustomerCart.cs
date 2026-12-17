using System.Collections.ObjectModel;

namespace ShopProject
{
    // One cart per authenticated customer session.
    public sealed class CustomerCart
    {
        public int UserID { get; private set; }

        public ObservableCollection<CartLine> Lines { get; private set; }

        public CustomerCart(int userID)
        {
            UserID = userID;
            Lines = new ObservableCollection<CartLine>();
        }
    }

    public sealed class CartLine
    {
        public int ProductID { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }

        public decimal Total
        {
            get { return Quantity * UnitPrice * (1m - Discount / 100m); }
        }
    }
}
