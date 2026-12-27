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
    /// <summary>
    /// Логика взаимодействия для ZakaziWindow.xaml
    /// </summary>
    public partial class ZakaziWindow : Window
    {
        DBContext db = new DBContext();
        List<Zakaz> zakazs = new List<Zakaz>();
        List<SostavZakaz> sostavZakaz = new List<SostavZakaz>();
        User currentUser = new User();

        public ZakaziWindow(User currentUser)
        {
            InitializeComponent();
            this.currentUser = currentUser;
            LoadZakaz();

            if (currentUser.RoleId == 1)
            {
                EditPanel.Visibility = Visibility.Visible;
                AddZakaz.Visibility = Visibility.Collapsed;
            }
            else
            {
                EditPanel.Visibility = Visibility.Collapsed;
                AddZakaz.Visibility = Visibility.Visible;
            }
        }

        private void LoadZakaz()
        {
            db = new DBContext(); // очистка кэша
            Zakaz_ListBox.Items.Clear();
            SostavZakaza_ListBox.Items.Clear();
            zakazs = db.Zakazs.Where(w => w.StatusId != 1).ToList();

            foreach (Zakaz z in zakazs)
            {
                WrapPanel mainPanel = new WrapPanel();
                mainPanel.Margin = new Thickness(5);

                var status = db.Statuses.FirstOrDefault(s => s.Id == z.StatusId);
                var client = db.Users.FirstOrDefault(u => u.Id == z.ClientId);

                TextBlock inform = new TextBlock();
                inform.TextWrapping = TextWrapping.Wrap;
                inform.Width = 170;

                string clientName = client.Familia;
                string statusName = status.Name;

                inform.Text = $"Заказ №{z.Id}\nКлиент: {clientName}\nСтатус: {statusName}\nСумма: {z.Sum:F2} руб.";

                mainPanel.Children.Add(inform);
                Zakaz_ListBox.Items.Add(mainPanel);
            }
        }

        private void LoadSostav(Zakaz currentZakaz)
        {
            SostavZakaza_ListBox.Items.Clear();
            sostavZakaz = db.SostavZakazs.Where(w => w.ZakazId == currentZakaz.Id).ToList();

            foreach (SostavZakaz sostav in sostavZakaz)
            {
                var tovar = db.Tovars.FirstOrDefault(t => t.Id == sostav.TovarId);
                var razmer = db.Razmers.FirstOrDefault(r => r.Id == sostav.RazmerId);

                if (tovar != null)
                {
                    WrapPanel mainPanel = new WrapPanel();
                    mainPanel.Margin = new Thickness(5);
                    mainPanel.Tag = sostav;

                    string basePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Images", "Tovari");
                    string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(basePath, tovar.Image));

                    if (!System.IO.File.Exists(fullPath))
                    {
                        fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(basePath, "picture.png"));
                    }

                    Image img = new Image();
                    img.Source = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
                    img.Width = 60;
                    img.Margin = new Thickness(5, 5, 15, 5);

                    TextBlock inform = new TextBlock();
                    inform.TextWrapping = TextWrapping.Wrap;
                    inform.Width = 400;
                    inform.VerticalAlignment = VerticalAlignment.Center;

                    string sizeName = razmer != null ? razmer.Name : "Неизвестен";
                    decimal itemSum = tovar.Stoimost * sostav.Kolichestvo;

                    inform.Text = $"{tovar.Name}\nПроизводитель:{db.Proizvodstvos.FirstOrDefault(f => f.Id == tovar.ProizvodstvoId).Name}" +
                        $"\nРазмер: {sizeName}\nЦена за ед.: {tovar.Stoimost.ToString("F2")} руб.\nКол-во: {sostav.Kolichestvo} шт.\nСумма: {itemSum:F2} руб.";

                    mainPanel.Children.Add(img);
                    mainPanel.Children.Add(inform);
                    SostavZakaza_ListBox.Items.Add(mainPanel);
                }
            }
        }

        private void PoshitatSum(Zakaz currentZ)
        {
            decimal total = 0;

            var items = db.SostavZakazs.Where(s => s.ZakazId == currentZ.Id).ToList();

            foreach (var item in items)
            {
                var t = db.Tovars.FirstOrDefault(x => x.Id == item.TovarId);
                if (t != null)
                {
                    total += t.Stoimost * item.Kolichestvo;
                }
            }

            var dbZakaz = db.Zakazs.FirstOrDefault(z => z.Id == currentZ.Id);
            if (dbZakaz != null)
            {
                dbZakaz.Sum = total;
                currentZ.Sum = total;
                db.SaveChanges();
            }
        }

        private void Zakaz_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Zakaz_ListBox.SelectedIndex > -1)
            {
                Zakaz selectedZakaz = zakazs[Zakaz_ListBox.SelectedIndex];
                LoadSostav(selectedZakaz);
            }
            else
            {
                SostavZakaza_ListBox.Items.Clear();
            }
        }

        private void AddTovar_btn_Click(object sender, RoutedEventArgs e)
        {
            if (Zakaz_ListBox.SelectedIndex > -1)
            {
                Zakaz selectedZakaz = zakazs[Zakaz_ListBox.SelectedIndex];

                User selectedClient = db.Users.FirstOrDefault(u => u.Id == selectedZakaz.ClientId);

                AdminCatalogWindow acw = new AdminCatalogWindow(selectedClient, selectedZakaz, currentUser);

                acw.ShowDialog();
                LoadZakaz();
            }
            else
            {
                MessageBox.Show("Сначала выберите заказ из списка", "Добавление товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Back_btn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow win = new MainWindow();
            win.Show();
            Close();
        }

        private void AddZakaz_Click(object sender, RoutedEventArgs e)
        {
            AddZakazWindow azw = new AddZakazWindow(currentUser);
            azw.ShowDialog();

            LoadZakaz();

        }

        private void EditKolichestvo_btn_Click(object sender, RoutedEventArgs e)
        {
            if (SostavZakaza_ListBox.SelectedIndex > -1 && Zakaz_ListBox.SelectedIndex > -1)
            {
                Zakaz currentZakaz = zakazs[Zakaz_ListBox.SelectedIndex];
                SostavZakaz currentSostav = sostavZakaz[SostavZakaza_ListBox.SelectedIndex];

                if (!int.TryParse(Tovar_Kolicheatvo.Text, out int kolichestvo) || kolichestvo < 0)
                {
                    MessageBox.Show("Введенное количество должно быть числом", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    if (kolichestvo > 0)
                    {
                        var tovar = db.Tovars.FirstOrDefault(t => t.Id == currentSostav.TovarId);
                        if (tovar != null)
                        {
                            currentSostav.Kolichestvo = kolichestvo;
                            db.SaveChanges();

                            LoadSostav(currentZakaz);
                            PoshitatSum(currentZakaz);

                            LoadZakaz();
                            MessageBox.Show("Количество успешно изменено", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    else
                    {
                        var tovar = db.Tovars.FirstOrDefault(t => t.Id == currentSostav.TovarId);
                        if (tovar != null)
                        {
                            db.SostavZakazs.Remove(currentSostav);
                            db.SaveChanges();
                            
                            PoshitatSum(currentZakaz);

                            LoadSostav(currentZakaz);
                            LoadZakaz();
                            MessageBox.Show("Позиция удалена из заказа", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите товар в составе заказа для изменения", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteZakaz_btn_Click(object sender, RoutedEventArgs e)
        {
            if (Zakaz_ListBox.SelectedIndex > -1)
            {
                Zakaz currentZ = zakazs[Zakaz_ListBox.SelectedIndex];

                var result = MessageBox.Show($"Отменить заказ?", "Отмена заказа", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    var itemsToRemove = db.SostavZakazs.Where(sz => sz.ZakazId == currentZ.Id).ToList();
                    db.SostavZakazs.RemoveRange(itemsToRemove);
                    db.Zakazs.Remove(currentZ);
                    db.SaveChanges();

                    MessageBox.Show("Заказ успешно отменен", "Отмена заказа", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadZakaz();
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ из списка для отмены", "Отмена заказа", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
