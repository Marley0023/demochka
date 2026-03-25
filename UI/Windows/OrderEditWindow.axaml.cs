using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace demo1;

public partial class OrderEditWindow : Window
{
    private readonly int? _orderId;

    public OrderEditWindow() : this(null)
    {
    }

    private readonly List<OrderItemDto> _items = new();

    public OrderEditWindow(int? orderId)
    {
        _orderId = orderId;
        InitializeComponent();

        cancelButton.Click += (_, _) => Close();
        saveButton.Click += async (_, _) => await SaveAsync();
        addItemButton.Click += (_, _) => AddItemToDraft();

        Loaded += async (_, _) => await OnLoadedAsync();
    }

    private async Task OnLoadedAsync()
    {
        try
        {
            pickupPointsComboBox.ItemsSource = await Db.GetPickupPointsAsync();
            usersComboBox.ItemsSource = await Db.GetUsersAsync();
            productsComboBox.ItemsSource = await Db.GetProductsForComboAsync();

            orderDatePicker.SelectedDate = DateTime.Today;
            deliveryDatePicker.SelectedDate = DateTime.Today.AddDays(1);
            orderStatusBox.Text = "Создан";

            if (_orderId.HasValue)
            {
                var order = await Db.GetOrderByIdAsync(_orderId.Value);
                if (order == null)
                {
                    await Dialogs.ShowErrorAsync(this, "Ошибка", "Заказ не найден.");
                    Close();
                    return;
                }

                orderNumberBox.Text = order.OrderNumber.ToString(CultureInfo.CurrentCulture);
                receiptCodeBox.Text = order.ReceiptCode.ToString(CultureInfo.CurrentCulture);
                orderDatePicker.SelectedDate = order.OrderDate.Date;
                deliveryDatePicker.SelectedDate = order.DeliveryDate.Date;
                orderStatusBox.Text = order.OrderStatus;

                if (order.PickupPointId.HasValue)
                    pickupPointsComboBox.SelectedItem =
                        (pickupPointsComboBox.ItemsSource as IEnumerable<PickupPointDto>)?
                            .FirstOrDefault(x => x.Id == order.PickupPointId.Value);

                if (order.UserId.HasValue)
                    usersComboBox.SelectedItem =
                        (usersComboBox.ItemsSource as IEnumerable<IdName>)?
                            .FirstOrDefault(x => x.Id == order.UserId.Value);

                var items = await Db.GetOrderItemsAsync(order.Id);
                _items.Clear();
                _items.AddRange(items);
                orderItemsListBox.ItemsSource = _items;
            }
            else
            {
                orderItemsListBox.ItemsSource = _items;
            }
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", ex.Message);
        }
    }

    private void AddItemToDraft()
    {
        if (productsComboBox.SelectedItem is not ProductComboItem product)
            return;

        if (!int.TryParse(quantityBox.Text?.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var qty) || qty <= 0)
        {
            _ = Dialogs.ShowErrorAsync(this, "Ошибка", "Введите корректное количество (целое > 0).");
            return;
        }

        var existing = _items.FirstOrDefault(x => x.ProductId == product.Id);
        if (existing != null)
            existing.Quantity += qty;
        else
            _items.Add(new OrderItemDto
            {
                ProductId = product.Id,
                Article = product.Article,
                ProductName = product.ProductName,
                Quantity = qty
            });

        orderItemsListBox.ItemsSource = null;
        orderItemsListBox.ItemsSource = _items;
        quantityBox.Text = "";
    }

    private async Task SaveAsync()
    {
        if (!int.TryParse(orderNumberBox.Text?.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var orderNumber))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Неверный номер заказа.");
            return;
        }
        if (!int.TryParse(receiptCodeBox.Text?.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var receiptCode))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Неверный код чека.");
            return;
        }

        if (!orderDatePicker.SelectedDate.HasValue || !deliveryDatePicker.SelectedDate.HasValue)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Выберите даты заказа и доставки.");
            return;
        }

        var orderStatus = orderStatusBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(orderStatus))
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Укажите статус заказа.");
            return;
        }

        var pickupPointId = (pickupPointsComboBox.SelectedItem as PickupPointDto)?.Id;
        var userId = (usersComboBox.SelectedItem as IdName)?.Id;

        if (_items.Count == 0)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка", "Добавьте хотя бы одну позицию.");
            return;
        }

        var order = new OrderInput
        {
            OrderNumber = orderNumber,
            OrderDate = orderDatePicker.SelectedDate!.Value.Date,
            DeliveryDate = deliveryDatePicker.SelectedDate!.Value.Date,
            PickupPointId = pickupPointId,
            UserId = userId,
            ReceiptCode = receiptCode,
            OrderStatus = orderStatus
        };

        var items = _items.Select(i => new OrderItemInput { ProductId = i.ProductId, Quantity = i.Quantity }).ToList();

        try
        {
            if (_orderId.HasValue)
                await Db.UpdateOrderAsync(_orderId.Value, order, items);
            else
                await Db.CreateOrderAsync(order, items);

            Close();
        }
        catch (Exception ex)
        {
            await Dialogs.ShowErrorAsync(this, "Ошибка сохранения", ex.Message);
        }
    }
}

