using up01.Models;
using System;
using System.Collections.Generic;
using System.IO;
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
    /// Логика взаимодействия для CatalogWindow.xaml
    /// </summary>
    public partial class CatalogWindow : Window
    {
        DBContext db = new DBContext();

        User currentUser = new User();

        List<Tovar> tovars = new List<Tovar>();
        List<Subcategory> subcategories = new List<Subcategory>();

        public CatalogWindow(User currentUser)
        {
            InitializeComponent();

            this.currentUser = currentUser;

            FIO.Content = currentUser.Familia + " " + currentUser.Imya + " " + currentUser.Otchestvo;

            Sortirovka.Items.Add("Стандартный вид");
            Sortirovka.Items.Add("По возрастанию цены");
            Sortirovka.Items.Add("По убыванию цены");
            Sortirovka.SelectedIndex = 0;

            subcategories = db.Subcategories.ToList();

            Filter.Items.Add("Все категории");
            foreach (Subcategory subcategory in subcategories)
                Filter.Items.Add(subcategory.Name);
            Filter.SelectedIndex = 0;


            LoadCatalog();
        }


        private void LoadCatalog()
        {
            ListBox_Tovar.Items.Clear();

            tovars = db.Tovars.ToList();

            if (Filter.SelectedIndex > 0)
            {
                int id = subcategories[Filter.SelectedIndex - 1].Id;

                List<Tovar> newTovars = new List<Tovar>();

                foreach (Tovar t in tovars)
                {
                    if (t.SubcategoryId == id)
                    {
                        newTovars.Add(t);
                    }
                }

                tovars = newTovars;
            }

            if (Sortirovka.SelectedIndex == 1)
            {
                tovars = tovars.OrderBy(t => t.Stoimost).ToList();
            }
            else if (Sortirovka.SelectedIndex == 2)
            {
                tovars = tovars.OrderByDescending(t => t.Stoimost).ToList();
            }

            string search = PoiskBox.Text.ToLower();

            if (search != "")
            {
                List<Tovar> searchTovars = new List<Tovar>();

                foreach (Tovar t in tovars)
                {
                    string name = t.Name == null ? "" : t.Name.ToLower();
                    string opisanie = t.Opisanie == null ? "" : t.Opisanie.ToLower();

                    if (name.Contains(search) || opisanie.Contains(search))
                    {
                        searchTovars.Add(t);
                    }
                }

                tovars = searchTovars;
            }

            ShowTovari();
        }

        private void ShowTovari()
        {
            ListBox_Tovar.Items.Clear();

            foreach (Tovar tovar in tovars)
            {
                WrapPanel mainPanel = new WrapPanel();

                string baseDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Images", "Tovari");

                string imageName = "picture.png";

                if (tovar.Image != null && tovar.Image != "")
                {
                    imageName = tovar.Image;
                }

                string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDirectory, imageName));

                Image img = new Image();
                img.Source = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
                img.Width = 200;
                img.Margin = new Thickness(10);

                StackPanel infoPanel = new StackPanel();
                infoPanel.Width = 300;

                var proizvodstvo = db.Proizvodstvos.FirstOrDefault(p => p.Id == tovar.ProizvodstvoId);
                string proizvodstvoName = "";

                if (proizvodstvo != null)
                {
                    proizvodstvoName = proizvodstvo.Name;
                }

                TextBlock name = new TextBlock();
                name.Text = proizvodstvoName + " | " + tovar.Name;
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.Margin = new Thickness(0, 0, 0, 10);
                name.TextWrapping = TextWrapping.Wrap;

                var subcategory = db.Subcategories.FirstOrDefault(s => s.Id == tovar.SubcategoryId);
                string categoryName = "";

                if (subcategory != null)
                {
                    categoryName = subcategory.Name;
                }

                TextBlock category = new TextBlock();
                category.Text = categoryName;

                int ostatok = GetOstatok(tovar);

                TextBlock ostatokText = new TextBlock();
                ostatokText.Text = "Осталось: " + ostatok;

                if (ostatok <= 3)
                {
                    ostatokText.Foreground = Brushes.OrangeRed;
                }

                TextBlock sostav = new TextBlock();
                sostav.Text = tovar.Sostav;
                sostav.TextWrapping = TextWrapping.Wrap;

                infoPanel.Children.Add(name);
                infoPanel.Children.Add(category);
                infoPanel.Children.Add(ostatokText);
                infoPanel.Children.Add(sostav);

                Label stoimost = new Label();
                stoimost.Content = GetStoimost(tovar).ToString("F2") + " руб.";
                stoimost.FontSize = 20;
                stoimost.Margin = new Thickness(10, 0, 0, 0);
                stoimost.VerticalAlignment = VerticalAlignment.Center;

                mainPanel.Children.Add(img);
                mainPanel.Children.Add(infoPanel);
                mainPanel.Children.Add(stoimost);

                ListBox_Tovar.Items.Add(mainPanel);
            }
        }


        private decimal GetStoimost(Tovar tovar)
        {
            List<SostavZakaz> allZakaziSTovarom = db.SostavZakazs.Where(w => w.TovarId == tovar.Id).ToList();
            List<SostavZakaz> zakaziOld = new List<SostavZakaz>();

            if (allZakaziSTovarom != null)
            {
                foreach(SostavZakaz zakazSostav in allZakaziSTovarom)
                {
                    Zakaz zakaz = db.Zakazs.FirstOrDefault(f => f.Id == zakazSostav.ZakazId);

                    DateTime proshliyMonth = DateTime.Now.AddMonths(-1);

                    if (zakaz.ClientId == currentUser.Id && zakaz.DateAndTimeStart.Month == proshliyMonth.Month)
                        zakaziOld.Add(zakazSostav);
                }

                if(zakaziOld.Count > 0)
                {
                    return tovar.Stoimost;
                }
                else
                {
                    return tovar.Stoimost - (tovar.Stoimost * Convert.ToDecimal(0.25));
                }
            }
            else
                return tovar.Stoimost;
        }

        private int GetOstatok(Tovar tovar)
        {
            int countPrihod = db.PrihodTovars.Where(w => w.TovarId == tovar.Id).Count();
            int countRashod = db.SostavZakazs.Where(w => w.TovarId == tovar.Id).Count();

            int ostatok = countPrihod - countRashod;

            return ostatok;
        }

        private void Back_btn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow mw = new MainWindow();
            mw.Show();
            Close();
        }

        private void EditSpisok_btn_Click(object sender, RoutedEventArgs e)
        {
            LoadCatalog();
        }

        private void ListBox_Tovar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Tovar currentTovar = tovars[ListBox_Tovar.SelectedIndex];

            TovarWindow tw = new TovarWindow(currentTovar, currentUser);
            tw.ShowDialog();
        }

        private void Korzina_btn_Click(object sender, RoutedEventArgs e)
        {
            KorzinaWindow kw = new KorzinaWindow(currentUser);
            kw.Show();
            Close();
        }
    }
}
