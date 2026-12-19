namespace GarthImgLab.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

sealed class MainVM(Func<Task<IReadOnlyList<Str>>> pickImgPathsAsync, Func<Str, Str, Task> showMsg)
    : ObservableObject;
