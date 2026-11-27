using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public interface IEmailService
{
    Task<bool> TrySendAsync(string to, string subject, string htmlBody);
}