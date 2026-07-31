using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AegentVMS.BAL
{
    public static class ClsBusinessData
    {

        public static DataTable GetCustomerTable()
        {
            DataTable dt = new DataTable("sp_SaveCustomer");
            dt.Columns.Add(new DataColumn("CustomerName", typeof(string)));
            dt.Columns.Add(new DataColumn("CustomerLastName", typeof(string)));

            return dt;
        }

        public static DataTable GetCustomerKeyTable()
        {
            DataTable dtcustomer = new DataTable("usp_Get_CustomerKeyData");
            dtcustomer.Columns.Add(new DataColumn("p_API", typeof(string)));
            dtcustomer.Columns.Add(new DataColumn("p_APIKey", typeof(string)));
            return dtcustomer;
        }

        public static DataTable GetCustomerKeyResultTable()
        {
            DataTable dtcustomer = new DataTable("CustomerKeyData");
            dtcustomer.Columns.Add(new DataColumn("CustomerID", typeof(int)));
            dtcustomer.Columns.Add(new DataColumn("API", typeof(string)));
            dtcustomer.Columns.Add(new DataColumn("APIkey", typeof(string)));
            dtcustomer.Columns.Add(new DataColumn("IsActive", typeof(bool)));
            return dtcustomer;
        }

        public static DataTable CustomerKeyTable()
        {
            DataTable dtcustomer = new DataTable("usp_Save_CustomerKeyData");
            dtcustomer.Columns.Add(new DataColumn("p_CustomerID", typeof(int)));
            dtcustomer.Columns.Add(new DataColumn("p_API", typeof(string)));
            dtcustomer.Columns.Add(new DataColumn("p_APIkey", typeof(string)));
            dtcustomer.Columns.Add(new DataColumn("p_IsActive", typeof(bool)));
            dtcustomer.Columns.Add(new DataColumn("p_CreateDate", typeof(DateTime)));
            return dtcustomer;
        }
    }
}
