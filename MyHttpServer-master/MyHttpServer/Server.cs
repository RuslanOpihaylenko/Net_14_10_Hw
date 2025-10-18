using System;
using System.Net;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using System.Web;

namespace MyHttpServer;

[Serializable]
public class Car
{
    public int Id { get; set; }
    public string? Model { get; set; }
    public int Year { get; set; }
    public float Price { get; set; }
    public string? Image { get; set; }
}

internal class Server
{
    private const int _PORT = 8083;
    private const string _HOST = "localhost"; //127.0.0.1
    static List<Car> cars = new List<Car>
    {
          new Car { Id = 1, Model = "BMW M4", Year = 2020, Price = 75000, Image = "images/bmw.png" },
        new Car { Id = 2, Model = "Tesla Model S", Year = 2022, Price = 95000, Image = "images/tesla.png" },
        new Car { Id = 3, Model = "Mercedes AMG GT", Year = 2019, Price = 120000, Image = "images/mercedes.png" }
    };
    static async Task Main(string[] args)
    {
        try
        {
            HttpListener server = new HttpListener();
            // http://localhost:8083/
            server.Prefixes.Add($"http://{_HOST}:{_PORT}/");
            server.Start();
            Console.WriteLine($"Server has been started on port {_PORT}");

            while (true)
            {
                HttpListenerContext ctx = await server.GetContextAsync();
                HttpListenerRequest request = ctx.Request;
                HttpListenerResponse response = ctx.Response;

                if (request.HttpMethod == "GET")
                {
                    string idParam = request.QueryString["id"];

                    if (!string.IsNullOrEmpty(idParam) && int.TryParse(idParam, out int id))
                    {
                        var car = cars.FirstOrDefault(c => c.Id == id);
                        if (car != null)
                        {
                            string html = $@"
                            <!DOCTYPE html>
                            <html lang='uk'>
                            <head>
                                <meta charset='UTF-8'>
                                <title>{car.Model}</title>
                                <link rel='stylesheet' href='./styles/style.css'>
                            </head>
                            <body>
                                <header>
                                    <h1>{car.Model}</h1>
                                    <p>Рік випуску: {car.Year}</p>
                                </header>

                                <main class='gallery'>
                                    <div class='car-card'>
                                        <img src='{car.Image}' alt='{car.Model}' />
                                        <h2>{car.Model}</h2>
                                        <p><b>Ціна:</b> ${car.Price}</p>
                                        <p><b>Рік:</b> {car.Year}</p>
                                    </div>
                                </main>

                                <footer>
                                    <p><a href='/'>← Назад до всіх авто</a></p>
                                    <p>© 2025 Автомобілі Мрії</p>
                                </footer>
                            </body>
                            </html>";

                            byte[] buffer = Encoding.UTF8.GetBytes(html);
                            response.ContentLength64 = buffer.Length;
                            response.ContentType = "text/html; charset=utf-8";
                            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                        }
                        else
                        {
                            response.StatusCode = 404;
                            byte[] buffer = Encoding.UTF8.GetBytes($"<h1>Автомобіль з id={id} не знайдено</h1>");
                            await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                        }
                    }
                    else
                    {
                        string rawPath = request.Url.AbsolutePath;
                        string decodedPath = HttpUtility.UrlDecode(rawPath);
                        string path = decodedPath.TrimStart('/');
                        if (string.IsNullOrEmpty(path))
                            path = "index.html";

                        string fullPath = Path.Combine("www", path);
                        string contentType = GetTypeContent(Path.GetExtension(fullPath));

                        if (File.Exists(fullPath) && contentType != String.Empty)
                        {
                            byte[] content = File.ReadAllBytes(fullPath);
                            response.ContentLength64 = content.Length;
                            response.ContentType = contentType + "; charset=utf-8";
                            await response.OutputStream.WriteAsync(content, 0, content.Length);
                        }
                        else
                        {
                            response.StatusCode = 404;
                        }
                    }
                }
                else if (request.HttpMethod == "POST" && request.HasEntityBody)
                {
                    using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
                    var json = reader.ReadToEnd();
                    try
                    {
                        Car? car = JsonSerializer.Deserialize<Car>(json);
                        if (car != null)
                        {
                            cars.Add(car);
                            response.ContentType = "application/json";
                            var result = new { status = "success", model = car.Model };
                            response.StatusCode = 201;
                            byte[] content = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(result));
                            response.ContentLength64 = content.Length;
                            await response.OutputStream.WriteAsync(content, 0, content.Length);
                        }
                    }
                    catch
                    {
                        response.StatusCode = 500;
                    }
                }
                else
                {
                    response.StatusCode = 404;
                }

                response.OutputStream.Close();
                response.Close();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static string GetTypeContent(string ext)
    {
        return ext switch
        {
            ".css" => "text/css",
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".html" => "text/html",
            _ => String.Empty
        };
    }
}