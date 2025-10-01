using System.Net;
using System.Net.Sockets;
using System.Text;

class Client
{
    private const int DEFAULT_BUFLEN = 512;
    private const string DEFAULT_PORT = "27015";

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "CLIENT SIDE";
        try
        {
            var ipAddress = IPAddress.Loopback;
            var remoteEndPoint = new IPEndPoint(ipAddress, int.Parse(DEFAULT_PORT));

            var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            await clientSocket.ConnectAsync(remoteEndPoint);
            Console.WriteLine("Підключення до сервера встановлено.");


            string[] commands = new string[6];
            commands[0] = "Time";
            commands[1] = "Date";
            commands[2] = "Kyiv";
            commands[3] = "Odessa";
            commands[4] = "Euro";
            commands[5] = "Bitcoin";

            var sendingTask = Task.Run(async () =>
            {
                while (true)
                {
                    Console.Clear();
                    Console.Write("1 - Час\n2 - Дата\n3 - Погода\n4 - Курс євро\n5 - Курс биткоін\n0 - Вихід\n");
                    var message = "";
                    int num = Convert.ToInt32(Console.ReadLine());
                    if (num == 1)
                        message = commands[0];
                    else if (num == 2)
                        message = commands[1];
                    else if (num == 3)
                    {
                        Console.WriteLine("Місто:\n1 - Одеса\n2 - Київ");
                        int cityNum = Convert.ToInt32(Console.ReadLine());
                        if (cityNum == 1)
                            message = commands[3];
                        else if (cityNum == 2)
                            message = commands[2];
                    }
                    else if (num == 4)
                        message = commands[4];
                    else if (num == 5)
                        message = commands[5];

                    else if (num == 0)
                        break;
                    else
                        Console.WriteLine("некоректна відповідь");

                    byte[] messageBytes = Encoding.UTF8.GetBytes(message);
                    await clientSocket.SendAsync(new ArraySegment<byte>(messageBytes), SocketFlags.None);
                    Console.WriteLine($"Повідомлення надіслано: {message}");
                }

                clientSocket.Shutdown(SocketShutdown.Send);
            });

            // завдання отримання повідомлень
            var receivingTask = Task.Run(async () =>
            {
                var buffer = new byte[DEFAULT_BUFLEN];
                while (true)
                {
                    int bytesReceived = await clientSocket.ReceiveAsync(buffer);
                    if (bytesReceived > 0)
                    {
                        var response = Encoding.UTF8.GetString(buffer, 0, bytesReceived);
                        // Console.Clear();
                        // Console.Title = $"Відповідь від сервера: {response}";
                        Console.WriteLine($"\nВідповідь від сервера: {response}");
                    }
                    else
                        // якщо сервер закрив з’єднання, вийти з циклу
                        break;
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