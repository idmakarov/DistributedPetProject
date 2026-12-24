using System;

namespace DesktopApp.Services.Dialog;

public interface IClosableDialog
{
    string Title => string.Empty;
    event Action<bool?>? RequestClose;
}