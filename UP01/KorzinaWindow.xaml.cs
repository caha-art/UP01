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
    /// Логика взаимодействия для KorzinaWindow.xaml
    /// </summary>
    public partial class KorzinaWindow : Window
    {
        DBContext db = new DBContext();

        List<SostavZakaz> sostavZakazs = new List<SostavZakaz>();

        User currentUser = new User();

        Zakaz currentZakaz = new Zakaz();

        public KorzinaWindow(User currentUser)
        {
            InitializeComponent();

            this.currentUser = currentUser;

            currentZakaz = db.Zakazs.FirstOrDefault(f => f.ClientId == currentUser.Id && f.StatusId == 1);


            LoadKorzina();
        }


        private void LoadKorzina()
        {
            Korzina_ListBox.Items.Clear();

            SumZakaz.Content = "0,00 руб.";
            Tovar_Name.Text = "";
            Tovar_Kolichestvo.Text = "";

            if (currentZakaz == null)
            {
                return;
            }

            decimal summaZakaza = 0;

            sostavZakazs = db.SostavZakazs
                .Where(s => s.ZakazId == currentZakaz.Id)
                .ToList();

            foreach (SostavZakaz sostav in sostavZakazs)
            {
                Tovar tovar = db.Tovars.FirstOrDefault(t => t.Id == sostav.TovarId);

                if (tovar != null)
                {
                    ShowKorzinaTovar(tovar, sostav);

                    decimal itemSum = tovar.Stoimost * sostav.Kolichestvo;
                    summaZakaza = summaZakaza + itemSum;
                }
            }

            SumZakaz.Content = summaZakaza.ToString("F2") + " руб.";

            var zakaz = db.Zakazs.FirstOrDefault(z => z.Id == currentZakaz.Id);

            if (zakaz != null)
            {
                zakaz.Sum = summaZakaza;
                db.SaveChanges();
            }
        }

        private void ShowKorzinaTovar(Tovar tovar, SostavZakaz sostav)
        {
            WrapPanel mainPanel = new WrapPanel();
            mainPanel.Margin = new Thickness(5);

            string baseDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Images", "Tovari");

            string imageName = "picture.png";

            if (tovar.Image != null && tovar.Image != "")
            {
                imageName = tovar.Image;
            }

            string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDirectory, imageName));

            if (!System.IO.File.Exists(fullPath))
            {
                fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDirectory, "picture.png"));
            }

            Image img = new Image();
            img.Source = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
            img.Width = 100;
            img.Margin = new Thickness(10);

            var razmer = db.Razmers.FirstOrDefault(r => r.Id == sostav.RazmerId);

            TextBlock inform = new TextBlock();
            inform.TextWrapping = TextWrapping.Wrap;
            inform.Width = 150;
            inform.VerticalAlignment = VerticalAlignment.Center;

            inform.Text = tovar.Name + "\nРазмер: " + razmer.Name + "\nКол-во: " + sostav.Kolichestvo + " шт.";

            decimal itemSum = tovar.Stoimost * sostav.Kolichestvo;

            Label stoimost = new Label();
            stoimost.Content = itemSum.ToString("F2") + " руб.";
            stoimost.FontSize = 16;
            stoimost.FontWeight = FontWeights.Bold;
            stoimost.Margin = new Thickness(10, 0, 0, 0);
            stoimost.VerticalAlignment = VerticalAlignment.Center;

            mainPanel.Children.Add(img);
            mainPanel.Children.Add(inform);
            mainPanel.Children.Add(stoimost);

            Korzina_ListBox.Items.Add(mainPanel);
        }


        private void Next_btn_Click(object sender, RoutedEventArgs e)
        {
            if (currentZakaz != null)
            {
                db.Zakazs.FirstOrDefault(f => f.Id == currentZakaz.Id).StatusId = 2;
                db.SaveChanges();

                MessageBox.Show("Заказ успешно оформлен\n" + "Сумма заказа: " + SumZakaz.Content, "оформление заказа",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                CatalogWindow cw = new CatalogWindow(currentUser);
                cw.Show();
                this.Close();
            }
        }

        private void Clear_btn_Click(object sender, RoutedEventArgs e)
        {
            if (currentZakaz != null)
            {
                var result = MessageBox.Show("Очистить корзину?", "очистка корзины", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    var itemsToRemove = db.SostavZakazs.Where(sz => sz.ZakazId == currentZakaz.Id).ToList();
                    db.SostavZakazs.RemoveRange(itemsToRemove);
                    db.Zakazs.Remove(currentZakaz);

                    db.SaveChanges();

                    currentZakaz = null;

                    LoadKorzina();

                }
            }

            MessageBox.Show("Корзина полностью очищена", "очистка корзины", MessageBoxButton.OK, MessageBoxImage.Information);
        }


        private void EditKolichestvo_btn_Click(object sender, RoutedEventArgs e)
        {
            int index = Korzina_ListBox.SelectedIndex;

            if (index > -1)
            {
                SostavZakaz current = sostavZakazs[index];

                int newKolichestvo = 0;

                try
                {
                    newKolichestvo = Convert.ToInt32(Tovar_Kolichestvo.Text);
                }
                catch
                {
                    MessageBox.Show("Введите количество числом", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (newKolichestvo > 0)
                {
                    if (newKolichestvo == 0)
                    {
                        RemoveTovar(current);
                        return;
                    }

                    int prihod = db.PrihodTovars.Where(p => p.TovarId == current.TovarId && p.RazmerId == current.RazmerId).Sum(p => p.Kolichestvo);

                    int rashod = db.SostavZakazs.Where(s => s.TovarId == current.TovarId && s.RazmerId == current.RazmerId).Sum(s => s.Kolichestvo);

                    int raznitsa = prihod - rashod + current.Kolichestvo;

                    if (newKolichestvo <= raznitsa)
                    {
                        var item = db.SostavZakazs.FirstOrDefault(s => s.Id == current.Id);

                        if (item != null)
                        {
                            item.Kolichestvo = newKolichestvo;
                            db.SaveChanges();

                            MessageBox.Show("Количество товара изменено", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadKorzina();
                        }
                    }
                    else
                    {
                        MessageBox.Show("На складе недостаточно товара.\nМаксимально доступно: " + raznitsa + " шт.", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show("Количество не может быть отрицательным", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Сначала выберите товар в списке", "Изменение количества", MessageBoxButton.OK, MessageBoxImage.Warning);
            }


        }

        private void RemoveTovar(SostavZakaz current)
        {
            db.SostavZakazs.Remove(current);
            db.SaveChanges();

            int remainingItems = db.SostavZakazs.Count(s => s.ZakazId == currentZakaz.Id);

            if (remainingItems == 0)
            {
                var zakaz = db.Zakazs.FirstOrDefault(z => z.Id == currentZakaz.Id);

                if (zakaz != null)
                {
                    db.Zakazs.Remove(zakaz);
                    db.SaveChanges();
                }

                currentZakaz = null;

                MessageBox.Show("Товар удален. Корзина пуста, заказ удален.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Товар удален из корзины.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            LoadKorzina();
        }


        private void Back_btn_Click(object sender, RoutedEventArgs e)
        {
            CatalogWindow cw = new CatalogWindow(currentUser);
            cw.Show();
            Close();
        }

        private void Korzina_ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Korzina_ListBox.SelectedIndex > -1)
            {
                SostavZakaz current = sostavZakazs[Korzina_ListBox.SelectedIndex];

                var tovar = db.Tovars.FirstOrDefault(f => f.Id == current.TovarId);
                var razmer = db.Razmers.FirstOrDefault(f => f.Id == current.RazmerId);

                Tovar_Name.Text = $"{tovar.Name} (Размер: {razmer.Name})";

                Tovar_Kolichestvo.Text = current.Kolichestvo.ToString();
            }
            else
            {
                Tovar_Name.Text = "";
                Tovar_Kolichestvo.Text = "";
            }
        }
    }
}
