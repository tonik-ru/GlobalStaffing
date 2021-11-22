using PaymentGatewayTester.Models;
using System;
using System.Windows.Forms;

namespace PaymentGatewayTester.Views
{
    public partial class InvoiceItemForm : Form
    {
        private readonly InvoiceItem _item;

        public InvoiceItemForm(InvoiceItem item)
        {
            InitializeComponent();
            _item = item;

            textBoxDesciption.Text = item.Description;
            textBoxNote.Text = item.Note;
            textBoxPrice.Text = item.Price.ToString();
            textBoxQty.Text = item.Qty.ToString();
        }

        private void buttonSave_Click(object sender, EventArgs e)
        {
            double.TryParse(textBoxPrice.Text, out double price);
            int.TryParse(textBoxQty.Text, out int qty);

            _item.Description = textBoxDesciption.Text;
            _item.Price = price;
            _item.Qty = qty;
            _item.Note = textBoxNote.Text;

            this.DialogResult = DialogResult.OK;            
        }
    }
}
