using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Hosting;
using System.Web.Http;
using System.Web.UI.WebControls;

namespace FrameworkDemo.Controllers
{
    public class CLFileController : ApiController
    {
        [HttpGet]
        [Route("api/files/download")]
        public HttpResponseMessage DownloadFile()
        {
            // HostingEnvironment is a built-in ASP.NET Framework class that provides information about the environment in which your web application runs.
            // ~ means the root folder of your ASP.NET web application.
            string filePath = HostingEnvironment.MapPath("~/App_Data/sample.txt");

            if(!File.Exists(filePath))
            {
                return Request.CreateResponse(HttpStatusCode.NotFound, "File Not Found");
            }

            HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK);

            // OpenRead(filePath): Opens the file for reading and returns a FileStream.
            // A stream lets code read data from a source progressively.
            // new StreamContent(...): Creates HTTP content from that stream.
            // This allows Web API to send the file data in the HTTP response.
            response.Content = new StreamContent(File.OpenRead(filePath));

            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/plain");

            // A response content header that gives the client information about how to handle the content.
            // new ContentDispositionHeaderValue("attachment"): Creates a Content - Disposition header with the disposition type attachment.
            // This tells a browser that the content should be treated as a download.
            response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                // "attachment" tells the client the content is intended for download.
                FileName = "sample.txt" // Sets the suggested download filename.
            };

            return response;

            /*
            HTTP/1.1 200 OK
            Content-Type: text/plain
            Content-Disposition: attachment; filename=sample.txt 
            */
        }
    }
}