using DbAccess.Abstractions.Repositories;
using DbAccess.Abstractions.UoW;
using DemoApp.Models;
using System.Windows;

namespace DemoApp
{
    public partial class MainWindow : Window
    {
        private readonly IRepository<Product> _productRepository;
        private readonly IUnitOfWork _uow;

        public MainWindow(IRepository<Product> productRepository, IUnitOfWork uow)
        {
            InitializeComponent();
            _productRepository = productRepository;
            _uow = uow;

            LoadProducts();
        }

        private async void LoadProducts(decimal minPrice = 0)
        {
            // Sử dụng Specification với biểu thức Lambda Expression
            // Bộ AST parser của bạn sẽ tự dịch sang: WHERE (Price >= @p0 AND IsDeleted = @p1)
            var spec = new ProductSpecification(p => p.Price >= minPrice);

            var products = await _productRepository.ListAsync(spec);
            ProductDataGrid.ItemsSource = products;
        }

        private async void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtName.Text) || !decimal.TryParse(TxtPrice.Text, out decimal price))
            {
                MessageBox.Show("Vui lòng nhập tên hợp lệ và giá trị số thực!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var product = new Product
            {
                Name = TxtName.Text,
                Price = price
            };

            // Framework tự xử lý điền thông tin IAuditable (CreatedBy, CreatedAt)
            await _productRepository.InsertAsync(product);
            _uow.Commit(); // Ghi nhận Transaction

            TxtName.Clear();
            TxtPrice.Clear();
            LoadProducts();
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            decimal.TryParse(TxtSearchPrice.Text, out decimal minPrice);
            LoadProducts(minPrice);
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (ProductDataGrid.SelectedItem is Product selectedProduct)
            {
                // Vì Product kế thừa ISoftDelete, framework sẽ chuyển lệnh DELETE thành UPDATE IsDeleted = 1
                await _productRepository.DeleteAsync(selectedProduct.Id);
                _uow.Commit();

                LoadProducts();
            }
            else
            {
                MessageBox.Show("Vui lòng chọn một dòng sản phẩm trên bảng để xóa!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}