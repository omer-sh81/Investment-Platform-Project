using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Investment_Platform_Project.Model
{
    public class Manager : User
    {
        
        public List<Client> ManagedClients { get; set; } = new List<Client>();

    }
}