using System.Net;
using System.Net.Sockets;
using System.Text;

class Client
{
    private const int DEFAULT_BUFLEN = 512;
    private const string DEFAULT_PORT = "27015";

    static async Task Main()
    {
        Console.Title = "CLIENT SIDE";
        try
        {
            var ipAddress = IPAddress.Loopback;
            var remoteEndPoint = new IPEndPoint(ipAddress, int.Parse(DEFAULT_PORT));

            var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            await clientSocket.ConnectAsync(remoteEndPoint);
            Console.WriteLine("Підключення до сервера встановлено.");

            string[] commands = new string[2];
            commands[0] = "Time";
            commands[1] = "Date";

            var sendingTask = Task.Run(async () =>
            {
                while (true)
                {
                    Console.Write("1 - Час\n2 - Дата\n3 - Вихід\n");
                    var message = "";
                    string num = Console.ReadLine();
                    if (num == "1")
                        message = commands[0];
                    else if (num == "2")
                        message = commands[1];
                    else if (num == "3")
                        break;
                    else
                        Console.WriteLine("некоректна відповідь");

                    byte[] messageBytes = Encoding.UTF8.GetBytes(message);
                    await clientSocket.SendAsync(new ArraySegment<byte>(messageBytes), SocketFlags.None);
                    Console.WriteLine($"Повідомлення надіслано: {message}");
                }

                clientSocket.Shutdown(SocketShutdown.Send);
            });

            var receivingTask = Task.Run(async () =>
            {
                while (true)
                {
                    var buffer = new byte[DEFAULT_BUFLEN];
                    int bytesReceived = await clientSocket.ReceiveAsync(new ArraySegment<byte>(buffer), SocketFlags.None);
                    if (bytesReceived > 0)
                    {
                        string response = Encoding.UTF8.GetString(buffer, 0, bytesReceived);
                        Console.Title = $"Відповідь від сервера: {response}";
                        Console.WriteLine($"Відповідь від сервера: {response}");
                    }
                    else
                    {
                        break;
                    }
                }
            });

            // очікування завершення обох завдань
            await Task.WhenAll(sendingTask, receivingTask);

            clientSocket.Close();
            Console.WriteLine("З’єднання з сервером закрито.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Сталася помилка: {ex.Message}");
        }
    }
}