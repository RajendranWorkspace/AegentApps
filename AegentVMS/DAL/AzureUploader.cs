using Azure.Storage.Blobs;
using System;
using System.IO;

namespace AegentVMS.DAL
{
    public class AzureUploader
    {
        //private readonly string blobServiceEndpoint = "https://youraccount.blob.core.windows.net";
        private readonly string containerName = "your-container-name";
        private readonly BlobServiceClient blobServiceClient;

        public AzureUploader()
        {
            string storageConnectionString = "Your-Azure-Storage-Connection-String";
            blobServiceClient = new BlobServiceClient(storageConnectionString);
        }

        public void UploadFilesToAzure(string sourceFolderPath)
        {
            try
            {
                string[] files = Directory.GetFiles(sourceFolderPath);

                foreach (string filePath in files)
                {
                    string fileName = Path.GetFileName(filePath);
                    UploadFileToAzure(filePath, fileName);
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private void UploadFileToAzure(string filePath, string fileName)
        {
            try
            {
                var blobContainerClient = blobServiceClient.GetBlobContainerClient(containerName);
                var blobClient = blobContainerClient.GetBlobClient(fileName);

                blobClient.Upload(filePath, overwrite: true);

            }
            catch (Exception ex)
            {
                throw ex;

            }
        }
    }
}


