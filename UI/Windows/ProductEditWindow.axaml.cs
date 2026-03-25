using Avalonia.Controls;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace demo1;

public partial class ProductEditWindow : Window
{
    private readonly int? _productId;

    public ProductEditWindow() : this(null)
    {
    }

    public ProductEditWindow(int? productId)
    {
        _productId = productId;
        InitializeComponent();

        saveButton.Click += async (_, _) => await SaveAsync();
        cancelButton.Click += (_, _) => Close();

        Loaded += async (_, _) => await OnLoadedAsync();
    }

    private async Task OnLoadedAsync()
    {
        try
        {
            categoryComboBox.ItemsSource = await Db.GetCategoriesAsync();
            manufacturerComboBox.ItemsSource = await Db.GetManufacturersAsync();
            supplierComboBox.ItemsSource = await Db.GetSuppliersAsync();

            if (_productId.HasValue)
            {
                var p = await Db.GetProductByIdAsync(_productId.Value);
                if (p == null)
                {
                    await Dialogs.ShowErrorAsync(this, "Ошибка", "Товар не найден.");
                    Close();
                    return;
                }

                articleBox.Text = p.Article;
                productNameBox.Text = p.ProductName;
                unitBox.Text = p.UnitOfMeasure;
                priceBox.Text = p.Price.ToString(CultureInfo.CurrentCulture);
                discountBox.Text = p.CurrentDiscount.ToString(CultureInfo.CurrentCulture);
                stockBox.Text = p.StockQuantity.ToString(CultureInfo.CurrentCulture);
                descriptionBox.Text = p.Description ?? "";
                photoBox.Text = p.Photo ?? "";

                if (p.CategoryId.HasValue)
                    categoryComboBox.SelectedItem =
                        (categoryComboBox.ItemsSource as System.Collections.Generic.IEnumerable<IdName>)?
                            .FirstOrDefault(x => x.Id == p.CategoryId.Value);

                if (p.ManufacturerId.HasValue)
                    manufacturerComboBox.SelectedItem = (manufacturerComboBox.ItemsSource as System.Collections.Generic.IEnumerable<IdName>)?.FirstOrDefault(x => x.Id == p.ManufacturerId.Value);

                if (p.SupplierId.HasValue)
                    supplierComboBox.SelectedItem = (supplierComboBox.ItemsSource as System.Collections.Generic.IEnumerable<IdName>)?.FirstOrDefault(x => x.Id == p.SupplierId.Value);
            }
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", ex.Message);
        }
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(articleBox.Text) ||
            string.IsNullOrWhiteSpace(productNameBox.Text) ||
            string.IsNullOrWhiteSpace(unitBox.Text))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Заполните обязательные поля: артикул, название, единица измерения.");
            return;
        }

        if (!decimal.TryParse(priceBox.Text?.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out var price))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Неверный формат цены.");
            return;
        }
        if (!int.TryParse(stockBox.Text?.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var stock))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Неверный формат количества на складе.");
            return;
        }
        if (!int.TryParse(discountBox.Text?.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var discount))
        {
            discount = 0;
        }

        int? categoryId = (categoryComboBox.SelectedItem as IdName)?.Id;
        int? manufacturerId = (manufacturerComboBox.SelectedItem as IdName)?.Id;
        int? supplierId = (supplierComboBox.SelectedItem as IdName)?.Id;

        var input = new ProductInput
        {
            Article = articleBox.Text.Trim(),
            ProductName = productNameBox.Text.Trim(),
            UnitOfMeasure = unitBox.Text.Trim(),
            Price = price,
            StockQuantity = stock,
            CurrentDiscount = discount,
            CategoryId = categoryId,
            ManufacturerId = manufacturerId,
            SupplierId = supplierId,
            Description = string.IsNullOrWhiteSpace(descriptionBox.Text) ? null : descriptionBox.Text.Trim(),
            Photo = string.IsNullOrWhiteSpace(photoBox.Text) ? null : photoBox.Text.Trim()
        };

        try
        {
            if (_productId.HasValue)
                await Db.UpdateProductAsync(_productId.Value, input);
            else
                await Db.CreateProductAsync(input);

            Close();
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка сохранения", ex.Message);
        }
    }
}

