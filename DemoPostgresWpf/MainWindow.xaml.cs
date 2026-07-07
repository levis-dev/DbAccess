using System;
using System.Collections.Generic;
using System.Windows;
using DbAccess.Abstractions.Repositories;
using DbAccess.Abstractions.UoW;
using DemoPostgresWpf.Models;

namespace DemoPostgresWpf
{
    public partial class MainWindow : Window
    {
        private readonly IRepository<PgProduct> _repo;
        private readonly IUnitOfWork _uow;

        public MainWindow(IRepository<PgProduct> repo, IUnitOfWork uow)
        {
            InitializeComponent();
            _repo = repo;
            _uow = uow;

            LoadData();
        }

        private async void LoadData()
        {
            decimal.TryParse(TxtMinPrice.Text, out decimal minPrice);
            int.TryParse(TxtSkip.Text, out int skip);
            int.TryParse(TxtTake.Text, out int take);

            // 1. Áp dụng AST Translator
            var spec = new PgProductSpecification(p => p.Price >= minPrice, skip, take);

            var data = await _repo.ListAsync(spec);
            DataGridProducts.ItemsSource = data;
        }

        private void BtnLoad_Click(object sender, RoutedEventArgs e) => LoadData();

        private async void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(TxtPrice.Text, out decimal price))
            {
                await _repo.InsertAsync(new PgProduct { Name = TxtName.Text, Price = price });
                _uow.Commit(); // Hoàn tất Transaction
                LoadData();
            }
        }

        private async void BtnBulkInsert_Click(object sender, RoutedEventArgs e)
        {
            var newList = new List<PgProduct>();
            var random = new Random();

            for (int i = 1; i <= 100; i++)
            {
                newList.Add(new PgProduct
                {
                    Name = $"Sản phẩm tự sinh {Guid.NewGuid().ToString().Substring(0, 5)}",
                    Price = random.Next(10, 500)
                });
            }

            // Gọi hàm InsertRangeAsync đã xây dựng ở Phase 7
            await _repo.InsertRangeAsync(newList);
            _uow.Commit();

            MessageBox.Show("Đã chèn thành công 100 dòng vào PostgreSQL bằng Dapper Bulk Insert!", "Thành công");
            LoadData();
        }
    }
}