using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Sockets;
using System.Windows.Forms;
using System.Threading;

class StreamClient
{
    static void Main()
    {
        Console.Title = "📷 Live Screen Sender";

        Console.Write("Server ünvanı (boş → 127.0.0.1): ");
        string serverIp = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(serverIp)) serverIp = "127.0.0.1";

        Console.Write("Port nömrəsi (boş → 9000): ");
        string portInput = Console.ReadLine();
        int serverPort = string.IsNullOrWhiteSpace(portInput) ? 9000 : int.Parse(portInput);

        Console.WriteLine($"Bağlantı qurulur: {serverIp}:{serverPort}");
        Console.WriteLine("Enter basıldıqda ekran yayımı başlayacaq...");

        while (true)
        {
            Console.WriteLine("▶ Canlı yayım işləyir...");
            StartStreaming(serverIp, serverPort);
        }
    }

    static void StartStreaming(string ip, int port)
    {
        try
        {
            while (!Console.KeyAvailable)
            {
                Rectangle screenArea = Screen.PrimaryScreen.Bounds;
                using Bitmap screenshot = new Bitmap(screenArea.Width, screenArea.Height);
                using (Graphics g = Graphics.FromImage(screenshot))
                    g.CopyFromScreen(Point.Empty, Point.Empty, screenArea.Size);

                using MemoryStream memStream = new MemoryStream();
                screenshot.Save(memStream, ImageFormat.Jpeg);
                byte[] imageData = memStream.ToArray();

                using TcpClient tcp = new TcpClient(ip, port);
                using NetworkStream netStream = tcp.GetStream();

                byte[] lengthBytes = BitConverter.GetBytes(imageData.Length);
                netStream.Write(lengthBytes, 0, 4);
                netStream.Write(imageData, 0, imageData.Length);

                Thread.Sleep(100);
            }

            Console.ReadKey(true);
            Console.WriteLine("⏹ Canlı yayım dayandırıldı.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Xəta baş verdi: " + ex.Message);
        }
    }
}
