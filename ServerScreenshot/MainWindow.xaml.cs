using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using Point = System.Drawing.Point;

namespace ScreenStreamServer
{
    public partial class MainView : Window
    {
        private bool running = false;
        private Thread? streamThread;
        private string serverIp;
        private int serverPort;

        public MainView()
        {
            InitializeComponent();
        }

        private void StartBtn_Click(object sender, RoutedEventArgs e)
        {
            serverIp = ServerIpBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(serverIp)) serverIp = "127.0.0.1";

            if (!int.TryParse(ServerPortBox.Text, out serverPort))
                serverPort = 9000;

            running = true;
            StartBtn.Visibility = Visibility.Collapsed;
            StopBtn.Visibility = Visibility.Visible;
            InfoText.Text = $"📡 Yayım başladı → {serverIp}:{serverPort}";

            streamThread = new Thread(StreamLoop) { IsBackground = true };
            streamThread.Start();
        }

        private void StopBtn_Click(object sender, RoutedEventArgs e)
        {
            running = false;
            StopBtn.Visibility = Visibility.Collapsed;
            StartBtn.Visibility = Visibility.Visible;
            InfoText.Text = "🛑 Yayım dayandırıldı.";
        }

        private void StreamLoop()
        {
            while (running)
            {
                try
                {
                    Rectangle screenArea = Screen.PrimaryScreen.Bounds;
                    using Bitmap screenshot = new Bitmap(screenArea.Width, screenArea.Height);
                    using (Graphics g = Graphics.FromImage(screenshot))
                        g.CopyFromScreen(Point.Empty, Point.Empty, screenArea.Size);

                    using MemoryStream memStream = new MemoryStream();
                    screenshot.Save(memStream, ImageFormat.Jpeg);
                    byte[] imageData = memStream.ToArray();

                    using TcpClient tcp = new TcpClient(serverIp, serverPort);
                    using NetworkStream netStream = tcp.GetStream();

                    byte[] lengthBytes = BitConverter.GetBytes(imageData.Length);
                    netStream.Write(lengthBytes, 0, lengthBytes.Length);
                    netStream.Write(imageData, 0, imageData.Length);

                    Dispatcher.Invoke(() =>
                        InfoText.Text = $"✅ Kadr göndərildi: {imageData.Length / 1024} KB");

                    Thread.Sleep(100);
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(() =>
                        InfoText.Text = $"⚠️ Xəta: {ex.Message}");
                    Thread.Sleep(1000);
                }
            }
        }
    }
}
