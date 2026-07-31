using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace AegentVMS.Common
{
    public class SecurityFactory
    {
        public string Decrypt(string cipherText)
        {
            try
            {
                throw new NotImplementedException();
            }
            catch
            {
                throw;
            }
        }

        public string Encrypt(string clearText)
        {
            try
            {
                throw new NotImplementedException();
            }
            catch
            {
                throw;
            }
        }

        public string Hash(string Data)
        {
            try
            {
                var Salt = SHA1.Create();
                var inputBytes = Encoding.ASCII.GetBytes(Data);
                var hash = Salt.ComputeHash(inputBytes);
                var sb = new StringBuilder();
                for (var i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("X2"));
                }
                return sb.ToString();
            }
            catch
            {

                throw;
            }
        }
    }
}
