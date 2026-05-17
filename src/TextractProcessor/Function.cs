using Amazon;
using Amazon.Lambda.Core;
using Amazon.Lambda.S3Events;
using Amazon.S3;
using Amazon.Textract;
using Amazon.Textract.Model;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace TextractDemo;
public class Function
{
    private static readonly AmazonTextractClient textractClient = new(RegionEndpoint.USEast1);
    private static readonly AmazonS3Client s3Client = new(RegionEndpoint.USEast1);

    // This handler will be triggered by the S3 event when a PDF is uploaded
    public async Task FunctionHandler(S3Event s3Event, ILambdaContext context)
    {
        foreach (var record in s3Event.Records)
        {
            // Extract the S3 bucket name and file name from the event
            var bucketName = record.S3.Bucket.Name;
            var objectKey = Uri.EscapeDataString(record.S3.Object.Key.Trim());

            try
            {
                // Call Textract to extract text from the PDF
                var documentText = await ExtractTextFromPdf(bucketName, objectKey);

                // Here, you can process the extracted text further (e.g., store it in a database)
                Console.WriteLine($"Extracted Text: {documentText}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing file: {ex.Message}");
            }
        }
    }

    // Call Textract to process the PDF and extract text
    private async Task<string> ExtractTextFromPdf(string bucketName, string objectKey)
    {
        Console.WriteLine($"Bucket: {bucketName}, ObjectKey: {objectKey}");

        var request = new DetectDocumentTextRequest
        {
            Document = new Document
            {
                S3Object = new Amazon.Textract.Model.S3Object
                {
                    Bucket = bucketName,
                    Name = objectKey
                }
            }
        };

        try
        {
            var response = await textractClient.DetectDocumentTextAsync(request);

            // Print the full response for debugging
            Console.WriteLine("Textract Response:");
            Console.WriteLine("Response Blocks Count: " + response.Blocks.Count);

            // Print details of each block for debugging, including coordinates (bounding box)
            foreach (var block in response.Blocks)
            {
                Console.WriteLine($"Block ID: {block.Id}, Block Type: {block.BlockType}");

                // Only process LINE blocks
                if (block.BlockType == "LINE")
                {
                    Console.WriteLine($"Line Text: {block.Text}");

                    // Print coordinates (bounding box) of the line
                    if (block.Geometry != null)
                    {
                        var boundingBox = block.Geometry.BoundingBox;
                        Console.WriteLine($"Bounding Box - Top: {boundingBox.Top}, Left: {boundingBox.Left}, Width: {boundingBox.Width}, Height: {boundingBox.Height}");
                    }
                }
            }

            // Extract and combine all text blocks into one string
            var extractedText = string.Join("\n", response.Blocks
                .FindAll(b => b.BlockType == "LINE")
                .ConvertAll(b => b.Text));

            return extractedText;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error calling Textract: {ex}");
            throw;
        }
    }
}