using AegentCamApp.DataContracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AegentVMSCamApp.DAL
{
    public interface ICommonService
    {
        void InsertCustomerData(CustomerRegister customerRegister);
    }
}
