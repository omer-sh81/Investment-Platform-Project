using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Investment_Platform_Project.Model
{
    public class Client : User
    {
        
        public List<Portfolio> Portfolios { get; set; } = new List<Portfolio>();

       
    }
}