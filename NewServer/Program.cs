using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Collections.Concurrent;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

class Server
{
    private const int DEFAULT_BUFLEN = 512;
    private const string DEFAULT_PORT = "27015";
    private static ConcurrentQueue<(Socket, byte[])> messageQueue = new ConcurrentQueue<(Socket, byte[])>();

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "SERVER SIDE";
        Console.WriteLine("Процес сервера запущено!");

        try
        {
            var ipAddress = IPAddress.Any;
            var localEndPoint = new IPEndPoint(ipAddress, int.Parse(DEFAULT_PORT));

            var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(localEndPoint); // await Task.Run(() => listener.Bind(localEndPoint));
            listener.Listen(10); // не блокує потік у тому сенсі, що не вимагає тривалих очікувань, тому для нього не передбачено асинхронну версію
            Console.WriteLine("Починається прослуховування інформації від клієнта.\nБудь ласка, запустіть клієнтську програму!");

            var clientSocket = await listener.AcceptAsync();
            Console.WriteLine("Підключення з клієнтською програмою встановлено успішно!");

            listener.Close();

            _ = ProcessMessages(); // var processMessagesTask = ProcessMessages();
            // знак підкреслення _ в C# називається discard (або "відкидання")
            // результат асинхронної операції не використовується, тому зберігати посилання на Task немає сенсу

            while (true)
            {
                var buffer = new byte[DEFAULT_BUFLEN];
                int bytesReceived = await clientSocket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None); // можуть бути вказані флаги OutOfBandInline, Peek, DontRoute, MaxIOVectorLength, Truncated
                // але всі ці флаги досить специфічні, деталі за посиланням https://learn.microsoft.com/uk-ua/dotnet/api/system.net.sockets.socketflags?view=net-9.0

                if (bytesReceived > 0)
                {
                    byte[] realData = buffer.Take(bytesReceived).ToArray();
                    messageQueue.Enqueue((clientSocket, realData));
                    Console.WriteLine($"Додано повідомлення до черги.");
                }
                else
                {
                    Console.WriteLine("Помилка при отриманні даних.");
                    break;
                }
            }

            clientSocket.Shutdown(SocketShutdown.Send);
            clientSocket.Close();
            Console.WriteLine("Процес сервера завершує свою роботу!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Сталася помилка: {ex.Message}");
        }
    }
    private static async Task ProcessMessages()
    {
        while (true)
        {
            if (messageQueue.TryDequeue(out var item))
            {
                var (clientSocket, buffer) = item;
                string message = Encoding.UTF8.GetString(buffer);
                Console.WriteLine($"Процес клієнта надіслав повідомлення: {message}");

                await Task.Delay(2000); // імітація складних обчислень на стороні сервера
                var response = "";
                DateTime now = DateTime.Now;

                if (message == "Date")
                    response = now.ToShortDateString();
                else if (message == "Time")
                    response = now.ToLongTimeString();
                else if (message == "Kyiv")
                    response = await GetWeather("Kyiv");
                else if (message == "Odessa")
                    response = await GetWeather("Odessa"); 
                else if (message == "Euro")
                    response = await GetExchangeRate();
                else if (message == "Bitcoin")
                    response = await GetBitcoinRate();
                else
                    response = "Unknown command";

                byte[] responseBytes = Encoding.UTF8.GetBytes(response);

                await clientSocket.SendAsync(new ArraySegment<byte>(responseBytes), SocketFlags.None);
                Console.WriteLine($"Процес сервера надсилає відповідь: {response}");
            }

            await Task.Delay(100);  // трохи відпочиваємо перед перевіркою черги :)
        }
    }

    static async Task<string> GetExchangeRate()
    {
        try
        {
            using var client = new HttpClient();

            var response = await client.GetStringAsync("https://api.exchangerate-api.com/v4/latest/EUR");

            var jsonDocument = JsonDocument.Parse(response);
            var rates = jsonDocument.RootElement.GetProperty("rates");

            if (rates.TryGetProperty("UAH", out var uahRate))
            {
                double rate = uahRate.GetDouble();
                string result = $"Актуальный курс EUR/UAH: {rate:F2} гривен за 1 евро";
                Console.WriteLine(result);
                Console.WriteLine($"Дата обновления: {DateTime.Now:dd.MM.yyyy HH:mm}");
                return result; 
            }

            return "Курс не найден";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при получении курса: {ex.Message}");
            return $"Ошибка: {ex.Message}";
        }
    }


    static async Task<string> GetBitcoinRate()
    {
        try
        {
            using var client = new HttpClient();

            var response = await client.GetStringAsync("https://api.coingecko.com/api/v3/simple/price?ids=bitcoin&vs_currencies=usd,uah");

            var jsonDocument = JsonDocument.Parse(response);
            var bitcoin = jsonDocument.RootElement.GetProperty("bitcoin");

            var usdRate = bitcoin.GetProperty("usd").GetDouble();
            var uahRate = bitcoin.GetProperty("uah").GetDouble();

            return $"BTC: ${usdRate:F2} | {uahRate:F2} грн";
        }
        catch (Exception ex)
        {
            return $"Помилка отримання курсу Bitcoin: {ex.Message}";
        }
    }

    static async Task<string> GetWeather(string city)
    {
        try
        {
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            var response = await client.GetStringAsync($"https://wttr.in/{city}?format=j1");

            using var jsonDocument = JsonDocument.Parse(response);
            var current = jsonDocument.RootElement.GetProperty("current_condition")[0];

            var temp = current.GetProperty("temp_C").GetString();
            var feelsLike = current.GetProperty("FeelsLikeC").GetString();
            var humidity = current.GetProperty("humidity").GetString();
            var description = current.GetProperty("weatherDesc")[0].GetProperty("value").GetString();
            var wind = current.GetProperty("windspeedKmph").GetString();

            return $"🌤 Погода в {city}:\n" +
                   $"Температура: {temp}°C\n" +
                   $"Відчувається як: {feelsLike}°C\n" +
                   $"Вологість: {humidity}%\n" +
                   $"Вітер: {wind} км/год\n" +
                   $"Стан: {description}";
        }
        catch (Exception ex)
        {
            return $"Помилка отримання погоди в {city}: {ex.Message}";
        }
    }

}