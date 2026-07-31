using Renci.SshNet;
using System;
using System.IO;

namespace AegentVMS.DAL
{
    public class SFTPUploader
    {
        private readonly string host = "your-sftp-host";
        private readonly int port = 22;  // Default SFTP port is 22
        private readonly string username = "your-username";
        private readonly string password = "your-password";
        private readonly string remoteDirectory = "/your/remote/directory/";

        public void UploadFile(string filePath)
        {
            SftpClient client = null;

            try
            {
                // Initialize the SFTP client
                client = new SftpClient(host, port, username, password);
                client.Connect();

                if (!client.IsConnected)
                {
                    return;
                }

                using (var fileStream = new FileStream(filePath, FileMode.Open))
                {
                    string remoteFileName = Path.Combine(remoteDirectory, Path.GetFileName(filePath)).Replace("\\", "/");
                    client.UploadFile(fileStream, remoteFileName);
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                // Ensure the SFTP client is properly closed
                if (client != null && client.IsConnected)
                {
                    client.Disconnect();
                    client.Dispose();
                }
            }
        }
    }
}
