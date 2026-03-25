using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace demo1;

public partial class MainMenuWindow : Window
{
    private readonly AppRole _role;
    private readonly int? _userId;
    private readonly string _fullName;

    private sealed class SortOption
    {
        public SortOption(ProductSortKey key, string label)
        {
            Key = key;
            Label = label;
        }

        public ProductSortKey Key { get; }
        public string Label { get; }

        public override string ToString() => Label;
    }

    public MainMenuWindow(AppRole role, string fullName, int? userId)
    {
        _role = role;
        _fullName = fullName;
        _userId = userId;

        InitializeComponent();

        roleLabel.Text = $"Вы вошли как: {_fullName} ({_role})";

        logoutButton.Click += (_, _) =>
        {
            var w = new MainWindow();
            w.Show();
            Close();
        };

        addProductButton.Click += async (_, _) => await AddProductAsync();
        editProductButton.Click += async (_, _) => await EditProductAsync();
        deleteProductButton.Click += async (_, _) => await DeleteProductAsync();

        addOrderButton.Click += async (_, _) => await AddOrderAsync();
        editOrderButton.Click += async (_, _) => await EditOrderAsync();
        deleteOrderButton.Click += async (_, _) => await DeleteOrderAsync();

        refreshProductsButton.Click += async (_, _) => await ReloadProductsAsync();
        productSearchBox.PropertyChanged += async (_, e) =>
        {
            if (e.Property.Name == "Text")
                await ReloadProductsAsync();
        };
        categoriesComboBox.SelectionChanged += async (_, _) => await ReloadProductsAsync();
        manufacturersComboBox.SelectionChanged += async (_, _) => await ReloadProductsAsync();
        productsSortComboBox.SelectionChanged += async (_, _) => await ReloadProductsAsync();

        Loaded += async (_, _) => await OnLoadedAsync();
    }

    public MainMenuWindow() : this(AppRole.Guest, "Гость", null)
    {
    }

    private async Task OnLoadedAsync()
    {
        var applyFiltersAndSort = _role == AppRole.Manager || _role == AppRole.Admin;
        productsFiltersPanel.IsVisible = applyFiltersAndSort;
        productsAdminPanel.IsVisible = _role == AppRole.Admin;
        ordersTab.IsVisible = _role == AppRole.Manager || _role == AppRole.Admin;
        ordersAdminPanel.IsVisible = _role == AppRole.Admin;

        productsSortComboBox.ItemsSource = new List<SortOption>
        {
            new SortOption(ProductSortKey.Default, "Без сортировки"),
            new SortOption(ProductSortKey.PriceAsc, "Цена ↑"),
            new SortOption(ProductSortKey.PriceDesc, "Цена ↓"),
            new SortOption(ProductSortKey.NameAsc, "Название А-Я"),
            new SortOption(ProductSortKey.StockDesc, "Склад (убыв.)"),
        };
        productsSortComboBox.SelectedIndex = 0;

        if (applyFiltersAndSort)
        {
            categoriesComboBox.ItemsSource = new List<IdName>();
            manufacturersComboBox.ItemsSource = new List<IdName>();
            try
            {
                categoriesComboBox.ItemsSource = await Db.GetCategoriesAsync();
                manufacturersComboBox.ItemsSource = await Db.GetManufacturersAsync();
            }
            catch (Exception ex)
            {
                await Dialogs.ShowErrorAsync(this, "Ошибка загрузки справочников", ex.Message);
            }
        }

        await ReloadProductsAsync();

        if (_role == AppRole.Manager || _role == AppRole.Admin)
        {
            try
            {
                ordersListBox.ItemsSource = await Db.GetOrdersAsync();
            }
            catch (Exception ex)
            {
                await Dialogs.ShowErrorAsync(this, "Ошибка загрузки заказов", ex.Message);
            }
        }
    }

    private async Task ReloadProductsAsync()
    {
        var applyFiltersAndSort = _role == AppRole.Manager || _role == AppRole.Admin;
        int? categoryId = (categoriesComboBox.SelectedItem as IdName)?.Id;
        int? manufacturerId = (manufacturersComboBox.SelectedItem as IdName)?.Id;
        var searchText = productSearchBox.Text;

        var selectedSort = productsSortComboBox.SelectedItem as SortOption;
        var sortKey = selectedSort?.Key ?? ProductSortKey.Default;

        try
        {
            productsListBox.ItemsSource = await Db.GetProductsAsync(
                categoryId,
                manufacturerId,
                searchText,
                sortKey,
                applyFiltersAndSort);
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка загрузки товаров", ex.Message);
        }
    }

    private ProductDto? GetSelectedProduct()
        => productsListBox.SelectedItem as ProductDto;

    private OrderDto? GetSelectedOrder()
        => ordersListBox.SelectedItem as OrderDto;

    private async Task AddProductAsync()
    {
        if (_role != AppRole.Admin) return;
        var dlg = new ProductEditWindow(null);
        await dlg.ShowDialog(this);
        await ReloadProductsAsync();
    }

    private async Task EditProductAsync()
    {
        if (_role != AppRole.Admin) return;
        var selected = GetSelectedProduct();
        if (selected == null)
            return;

        var dlg = new ProductEditWindow(selected.Id);
        await dlg.ShowDialog(this);
        await ReloadProductsAsync();
    }

    private async Task DeleteProductAsync()
    {
        if (_role != AppRole.Admin) return;
        var selected = GetSelectedProduct();
        if (selected == null) return;

        try
        {
            await Db.DeleteProductAsync(selected.Id);
            await ReloadProductsAsync();
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка удаления товара", ex.Message);
        }
    }

    private async Task AddOrderAsync()
    {
        if (_role != AppRole.Admin) return;
        var dlg = new OrderEditWindow(null);
        await dlg.ShowDialog(this);
        ordersListBox.ItemsSource = await Db.GetOrdersAsync();
    }

    private async Task EditOrderAsync()
    {
        if (_role != AppRole.Admin) return;
        var selected = GetSelectedOrder();
        if (selected == null) return;

        var dlg = new OrderEditWindow(selected.Id);
        await dlg.ShowDialog(this);
        ordersListBox.ItemsSource = await Db.GetOrdersAsync();
    }

    private async Task DeleteOrderAsync()
    {
        if (_role != AppRole.Admin) return;
        var selected = GetSelectedOrder();
        if (selected == null) return;

        try
        {
            await Db.DeleteOrderAsync(selected.Id);
            ordersListBox.ItemsSource = await Db.GetOrdersAsync();
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка удаления заказа", ex.Message);
        }
    }
}

