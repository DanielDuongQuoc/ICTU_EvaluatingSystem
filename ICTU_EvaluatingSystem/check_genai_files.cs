using System;
using System.IO;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Files;

class Program
{
    static async Task Main()
    {
        var client = new Client("fake-key");
        var filePath = "test.pdf";
        File.WriteAllBytes(filePath, new byte[100]);
        // Compile check
        var uploadRes = await client.Files.UploadFileAsync(filePath, new UploadFileConfig { MimeType = "application/pdf" });
        Console.WriteLine(uploadRes.Uri);
        
        var reqPart = Google.GenAI.Types.Part.FromUri(uploadRes.Uri, "application/pdf");
    }
}
