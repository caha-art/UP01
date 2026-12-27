
using up01.Models;
using System;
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

namespace up01
{
    public partial class AddZakazWindow : Window
    {
        DBContext db = new DBContext();

        List<User> users = new List<User>();

        User currentUser;

        public AddZakazWindow(User user)
        {
            InitializeComponent();

            currentUser = user;

            users = db.Users.Where(u => u.RoleId == 3).ToList();

            for (int i = 0; i < users.Count; i++)
            {
                User client = users[i];
                Clients.Items.Add(client.Familia + " " + client.Imya + " " + client.Otchestvo);
            }
        }

        private void AddZakaz_btn_Click(object sender, RoutedEventArgs e)
        {
            int index = Clients.SelectedIndex;

            if (index != -1)
            {
                User selectedClient = users[index];

                Zakaz zakaz = new Zakaz();
                zakaz.ClientId = selectedClient.Id;
                zakaz.DateAndTimeStart = DateTime.Now;
                zakaz.Sum = 0;
                zakaz.StatusId = 2;

                db.Zakazs.Add(zakaz);
                db.SaveChanges();

                AdminCatalogWindow window = new AdminCatalogWindow(selectedClient, zakaz, currentUser);
                window.ShowDialog();

                Close();
            }
            else
            {
                MessageBox.Show("Необходимо выбрать клиента", "Создание заказа", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}