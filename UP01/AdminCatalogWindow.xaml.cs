using up01.Models;
using System;
using System.Collections.Generic;
using System.Data;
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
    /// <summary>
    /// Логика взаимодействия для AdminCatalogWindow.xaml
    /// </summary>

    public partial class AdminCatalogWindow : Window
    {
        DBContext db = new DBContext();

        User client = new User();
        User currentUser = new User();
        Zakaz zakaz = new Zakaz();

        List<Tovar> catalogTovars = new List<Tovar>();
        List<Razmer> currentRazmers = new List<Razmer>();
        List<Subcategory> subcategories = new List<Subcategory>();

        public AdminCatalogWindow(User client, Zakaz zakaz, User currentUser)
        {
            InitializeComponent();

            this.client = client;
            this.currentUser = currentUser;
            this.zakaz = zakaz;

            string clientName = client.Familia + " " + client.Imya;
            InfoZakaz.Content = "Заказ №" + zakaz.Id + "\nДата: " + zakaz.DateAndTimeStart.ToString("dd.MM.yyyy HH:mm") + "\nКлиент: " + clientName;

            Sortirovka.Items.Add("Стандартный вид");
            Sortirovka.Items.Add("По возрастанию цены");
            Sortirovka.Items.Add("По убыванию цены");
            Sortirovka.SelectedIndex = 0;

            subcategories = db.Subcategories.ToList();

            Filter.Items.Add("Все категории");

            foreach (Subcategory subcategory in subcategories)
            {
                Filter.Items.Add(subcategory.Name);
            }

            Filter.SelectedIndex = 0;

            LoadSostav();
            LoadCatalog();
        }

        private void LoadSostav()
        {
            SostavZakaza_ListBox.Items.Clear();

            var items = db.SostavZakazs.Where(s => s.ZakazId == zakaz.Id).ToList();

            foreach (var item in items)
            {
                Tovar tovar = db.Tovars.FirstOrDefault(t => t.Id == item.TovarId);
                Razmer razmer = db.Razmers.FirstOrDefault(r => r.Id == item.RazmerId);

                if (tovar == null)
                {
                    continue;
                }

                string razmerName = razmer.Name;

                TextBlock tb = new TextBlock();
                tb.TextWrapping = TextWrapping.Wrap;
                tb.Margin = new Thickness(2);
                tb.Text = tovar.Name + " (Размер " + razmerName + ") x " + item.Kolichestvo;

                SostavZakaza_ListBox.Items.Add(tb);
            }
        }

        private void LoadCatalog()
        {
            Tovari_ListBox.Items.Clear();
            catalogTovars.Clear();
            Razmer_ListBox.Items.Clear();
            currentRazmers.Clear();

            catalogTovars = db.Tovars.ToList();

            if (Filter.SelectedIndex > 0)
            {
                int selectedId = subcategories[Filter.SelectedIndex - 1].Id;

                List<Tovar> filteredTovars = new List<Tovar>();

                foreach (Tovar tovar in catalogTovars)
                {
                    if (tovar.SubcategoryId == selectedId)
                    {
                        filteredTovars.Add(tovar);
                    }
                }

                catalogTovars = filteredTovars;
            }

            if (Sortirovka.SelectedIndex == 1)
            {
                catalogTovars = catalogTovars.OrderBy(t => t.Stoimost).ToList();
            }
            else
            {
                if (Sortirovka.SelectedIndex == 2)
                {
                    catalogTovars = catalogTovars.OrderByDescending(t => t.Stoimost).ToList();
                }
            }

            string search = PoiskBox.Text.ToLower();

            if (search != "")
            {
                List<Tovar> searchTovars = new List<Tovar>();

                foreach (Tovar tovar in catalogTovars)
                {
                    string name = tovar.Name == null ? "" : tovar.Name.ToLower();
                    string opisanie = tovar.Opisanie == null ? "" : tovar.Opisanie.ToLower();

                    if (name.Contains(search) || opisanie.Contains(search))
                    {
                        searchTovars.Add(tovar);
                    }
                }

                catalogTovars = searchTovars;
            }

            foreach (Tovar tovar in catalogTovars)
            {
                var proizvodstvo = db.Proizvodstvos.FirstOrDefault(p => p.Id == tovar.ProizvodstvoId);
                string prodName = "Не указано";

                if (proizvodstvo != null)
                {
                    prodName = proizvodstvo.Name;
                }

                WrapPanel panel = new WrapPanel();
                panel.Margin = new Thickness(5);

                TextBlock inform = new TextBlock();
                inform.TextWrapping = TextWrapping.Wrap;
                inform.Width = 380;

                inform.Text = "Товар: " + tovar.Name + "\nПроизводство: " + prodName + "\nЦена: " + Convert.ToString(tovar.Stoimost) + " руб.";

                panel.Children.Add(inform);
                Tovari_ListBox.Items.Add(panel);
            }
        }

        private void EditSpisok_btn_Click(object sender, RoutedEventArgs e)
        {
            LoadCatalog();
        }
        private void AddToZakaz_Click(object sender, RoutedEventArgs e)
        {
            if (Tovari_ListBox.SelectedIndex == -1)
            {
                MessageBox.Show("Выберите товар из каталога", "Добавление товара", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Razmer_ListBox.SelectedIndex == -1)
            {
                MessageBox.Show("Выберите размер", "Добавление товара", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int count = 0;

            if (KolichestvoBox.Text != "")
            {
                try
                {
                    count = Convert.ToInt32(KolichestvoBox.Text);
                }
                catch
                {
                    count = 0;
                }
            }

            if (count <= 0)
            {
                MessageBox.Show("Введите правильное количество", "Добавление товара", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Tovar selectedTovar = catalogTovars[Tovari_ListBox.SelectedIndex];
            Razmer selectedRazmer = currentRazmers[Razmer_ListBox.SelectedIndex];

            int tovarId = selectedTovar.Id;
            int razmerId = selectedRazmer.Id;

            int prihod = db.PrihodTovars.Where(p => p.TovarId == tovarId && p.RazmerId == razmerId).Sum(p => p.Kolichestvo);

            int rashod = db.SostavZakazs.Where(s => s.TovarId == tovarId && s.RazmerId == razmerId).Sum(s => s.Kolichestvo);

            int raznitsa = prihod - rashod;

            if (count > raznitsa)
            {
                MessageBox.Show("На складе недостаточно товара\nДоступно: " + raznitsa + " шт.", "Добавление товара", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var existingItem = db.SostavZakazs.FirstOrDefault(s => s.ZakazId == zakaz.Id && 
                    s.TovarId == tovarId && s.RazmerId == razmerId);

            if (existingItem == null)
            {
                SostavZakaz newSostav = new SostavZakaz();
                newSostav.ZakazId = zakaz.Id;
                newSostav.TovarId = tovarId;
                newSostav.RazmerId = razmerId;
                newSostav.Kolichestvo = count;

                db.SostavZakazs.Add(newSostav);
            }
            else
            {
                existingItem.Kolichestvo += count;
            }

            var dbZakaz = db.Zakazs.FirstOrDefault(z => z.Id == zakaz.Id);

            if (dbZakaz != null)
            {
                dbZakaz.Sum += selectedTovar.Stoimost * count;
            }

            db.SaveChanges();

            MessageBox.Show("Товар добавлен", "Добавление товара", MessageBoxButton.OK, MessageBoxImage.Information);

            if (currentUser.RoleId == 2)
            {
                LoadSostav();
                KolichestvoBox.Text = "1";
            }
            else
            {
                Close();
            }
        }

        private void Tovari_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Razmer_ListBox.Items.Clear();
            currentRazmers.Clear();

            if (Tovari_ListBox.SelectedIndex != -1)
            {
                Tovar selectedTovar = catalogTovars[Tovari_ListBox.SelectedIndex];

                var sizes = db.PrihodTovars.Where(p => p.TovarId == selectedTovar.Id).Select(p => p.Razmer).Distinct().ToList();

                foreach (var razmer in sizes)
                {
                    currentRazmers.Add(razmer);
                    Razmer_ListBox.Items.Add(razmer.Name);
                }

                if (currentRazmers.Count != 0)
                {
                    Razmer_ListBox.SelectedIndex = 0;
                }
            }
        }

    }
}
