using Avalonia.Controls;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using System.Threading.Tasks;

namespace demo1;

internal static class Dialogs
{
    public static async Task ShowErrorAsync(Window owner, string title, string message)
    {
        var messageBox = MessageBoxManager.GetMessageBoxStandard(
            title,
            message,
            ButtonEnum.Ok,
            Icon.Error);

        if (owner is not null)
            await messageBox.ShowWindowDialogAsync(owner);
        else
            await messageBox.ShowAsync();
    }
}

