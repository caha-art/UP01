using up01.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    /// Логика взаимодействия для TovarWindow.xaml
    /// </summary>
    public partial class TovarWindow : Window
    {
        DBContext db = new DBContext();
        Tovar currentTovar = new Tovar();
        User currentUser = new User();

        public TovarWindow(Tovar tovar, User user)
        {
            InitializeComponent();

            currentTovar = tovar;
            currentUser = user;

            Tovar_name.Content = currentTovar.Name;
            Tovar_opisanie.Text = currentTovar.Opisanie;
            Tovar_sostav.Text = currentTovar.Sostav;
            Tovar_stoimost.Content = currentTovar.Stoimost.ToString("F2") + " руб.";
            Tovar_category.Content = db.Subcategories.FirstOrDefault(f => f.Id == currentTovar.SubcategoryId).Name;
            Tovar_proizvodstvo.Content = db.Proizvodstvos.FirstOrDefault(p => p.Id == currentTovar.ProizvodstvoId).Name;

            LoadImage();

            var sizes = db.PrihodTovars.Where(pt => pt.TovarId ==
            currentTovar.Id).Select(pt => pt.Razmer.Name).Distinct().ToList();

            tovar_razmer.Items.Clear();

            if (sizes.Count > 0)
            {
                foreach (var size in sizes)
                {
                    tovar_razmer.Items.Add(size);
                }
                tovar_razmer.SelectedIndex = 0;
            }
            else
            {
                tovar_razmer.Items.Add("Нет в наличии");
                tovar_razmer.IsEnabled = false;
            }
        }


        private void LoadImage()
        {
            string basePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "Images", "Tovari");

            string fullPath = "";
            if (currentTovar.Image == null)
            {
                fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(basePath, "picture.png"));
            }
            else
            {
                fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(basePath, currentTovar.Image));
            }

            img.Source = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
        }

        private void Add_Korzina_btn_Click(object sender, RoutedEventArgs e)
        {
            if (tovar_razmer.SelectedItem != null)
            {
                string selectRazmer = tovar_razmer.SelectedItem.ToString();

                if (selectRazmer != "Нет в наличии")
                {
                    int kolichestvo;

                    try
                    {
                        kolichestvo = Convert.ToInt32(TovarKolichestvo.Text);
                    }
                    catch
                    {
                        MessageBox.Show("Введите корректное количество", "Добавление в корзину", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (kolichestvo > 1)
                    {
                        Razmer razmer = db.Razmers.FirstOrDefault(r => r.Name == selectRazmer);

                        int prihod = 0;
                        int rashod = 0;

                        var prihodList = db.PrihodTovars.Where(p => p.TovarId == currentTovar.Id && p.RazmerId == razmer.Id).ToList();
                        var rashodList = db.SostavZakazs.Where(s => s.TovarId == currentTovar.Id && s.RazmerId == razmer.Id).ToList();

                        foreach (var item in prihodList)
                        {
                            prihod = prihod + item.Kolichestvo;
                        }

                        foreach (var item in rashodList)
                        {
                            rashod = rashod + item.Kolichestvo;
                        }

                        int ostatok = prihod - rashod;

                        if (ostatok > 0 && kolichestvo < ostatok)
                        {
                            AddTovarToZakaz(razmer, kolichestvo);

                            MessageBox.Show("Товар успешно добавлен в корзину.\nРазмер: " + selectRazmer +
                                "\nКоличество: " + kolichestvo + " шт.",
                                "Добавление в корзину", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("Недостаточно товара на складе. Доступно: " + ostatok + " шт.",
                                "Добавление в корзину", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Количество должно быть больше нуля", 
                            "Добавление в корзину", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show("Данный размер отсутствует", 
                        "Добавление в корзину", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Выберите размер", "Добавление в корзину", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AddTovarToZakaz(Razmer razmer, int kolichestvo)
        {
            Zakaz currentZakaz = db.Zakazs.FirstOrDefault(z => z.ClientId == currentUser.Id && z.StatusId == 1);

            if (currentZakaz == null)
            {
                currentZakaz = new Zakaz();
                currentZakaz.ClientId = currentUser.Id;
                currentZakaz.StatusId = 1;
                currentZakaz.DateAndTimeStart = DateTime.Now;
                currentZakaz.Sum = 0;

                db.Zakazs.Add(currentZakaz);
                db.SaveChanges();
            }

            SostavZakaz existingItem = db.SostavZakazs.FirstOrDefault(s => s.ZakazId == currentZakaz.Id && 
                s.TovarId == currentTovar.Id && s.RazmerId == razmer.Id);

            if (existingItem == null)
            {
                SostavZakaz newItem = new SostavZakaz();
                newItem.ZakazId = currentZakaz.Id;
                newItem.TovarId = currentTovar.Id;
                newItem.RazmerId = razmer.Id;
                newItem.Kolichestvo = kolichestvo;

                db.SostavZakazs.Add(newItem);
            }
            else
            {
                existingItem.Kolichestvo = existingItem.Kolichestvo + kolichestvo;
            }

            currentZakaz.Sum = currentZakaz.Sum + currentTovar.Stoimost * kolichestvo;

            db.SaveChanges();
        }
    }
}
