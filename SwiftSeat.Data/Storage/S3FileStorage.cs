using Amazon.S3;
using Amazon.S3.Model;
using SwiftSeat.Data.Configuration;
namespace SwiftSeat.Data.Storage;
public class S3FileStorage(IAmazonS3 s3,StorageOptions options):IFileStorage
{
    public async Task SaveAsync(string key,Stream content){await s3.PutObjectAsync(new PutObjectRequest{BucketName=options.BucketName,Key=key,InputStream=content,AutoCloseStream=false,ContentType=key.EndsWith(".png")?"image/png":key.EndsWith(".jpg")?"image/jpeg":key.EndsWith(".pdf")?"application/pdf":"application/octet-stream"});}
    public async Task<Stream> ReadAsync(string key){using var response=await s3.GetObjectAsync(options.BucketName,key);var buffer=new MemoryStream();await response.ResponseStream.CopyToAsync(buffer);buffer.Position=0;return buffer;}
    public async Task DeleteAsync(string key){await s3.DeleteObjectAsync(options.BucketName,key);}
    public async Task<bool> ExistsAsync(string key){try{await s3.GetObjectMetadataAsync(new GetObjectMetadataRequest{BucketName=options.BucketName,Key=key});return true;}catch(AmazonS3Exception e) when(e.StatusCode==System.Net.HttpStatusCode.NotFound){return false;}}
}
