using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public interface IUnitOfWork
{
    Task SaveChangesAsync();
    Task ExecuteInTransactionAsync(Func<Task> action);
}
