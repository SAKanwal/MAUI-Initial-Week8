using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Week3_L1.Services
{
    public interface IDialogService
    {
        Task<string?> ShowPromptAsync(string title, string message);
        Task ShowAlertAsync(string title, string message, string cancel);
    }
}
