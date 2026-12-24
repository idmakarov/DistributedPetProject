using System.Threading.Tasks;
using DesktopApp.ViewModels;

namespace DesktopApp.Services.Dialog;

public interface IDialogService
{
    Task<bool?> ShowDialogAsync<TViewModel>() where TViewModel : ViewModelBase, IClosableDialog;
}