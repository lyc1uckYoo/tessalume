using System.Windows;
using Microsoft.Win32;

namespace Tessalume.App.Features.Personalization.ArtworkWorkbench.Infrastructure;

internal static class ArtworkWorkbenchFileDialogs
{
    public static string? ChooseImage(Window owner, string regionName, string modeName)
    {
        var dialog = new OpenFileDialog
        {
            Title = $"为{regionName}选择{modeName}图片",
            Filter = PersonalImageStore.ImageFilter,
            Multiselect = false,
            CheckFileExists = true,
        };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }

}
