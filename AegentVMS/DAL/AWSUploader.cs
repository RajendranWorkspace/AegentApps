using Amazon.S3;
using Amazon.S3.Model;
using Amazon;
using System;
using System.IO;
using Amazon.S3.Transfer;

namespace AegentCamApp.DAL
{
    public class AWSUploader
    {
        private readonly string bucketName = "your-bucket-name"; 
        private readonly IAmazonS3 s3Client;

        public AWSUploader()
        {
            s3Client = new AmazonS3Client(); 
        }

        public void UploadFilesToAWS(string sourceFolderPath)
        {
            try
            {
                string[] files = Directory.GetFiles(sourceFolderPath);

                foreach (string filePath in files)
                {
                    string fileName = Path.GetFileName(filePath);
                    UploadFileToAWS(filePath, fileName);
                }

                Console.WriteLine("All files uploaded to AWS successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error uploading files to AWS: {ex.Message}");
            }
        }

        private void UploadFileToAWS(string filePath, string fileName)
        {
            try
            {
                var fileTransferUtility = new TransferUtility(s3Client);

                fileTransferUtility.Upload(filePath, bucketName, fileName);

                Console.WriteLine($"Uploaded {fileName} to AWS S3.");
            }
            catch (AmazonS3Exception e)
            {
                Console.WriteLine($"Error encountered on server. Message:'{e.Message}' when writing an object");
            }
            catch (Exception e)
            {
                Console.WriteLine($"Unknown error encountered. Message:'{e.Message}' when writing an object");
            }
        }
    }
}

