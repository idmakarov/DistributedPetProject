using System;

namespace DesktopApp.Services;

public interface IClosableDialog
{
    string Title => string.Empty;
    event Action<bool?>? RequestClose;
}