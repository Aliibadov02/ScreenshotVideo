using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace StreamApp
{
    public partial class MainView : Window
    {
        private TcpListener? server;
        private bool running = false;

        public MainView()
        {
            InitializeComponent();
        }

        private async void HandleStart(object sender, RoutedEventArgs e)
        {
            try
            {
                string text = ServerBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(text)) text = "127.0.0.1:9000";

                string[] parts = text.Split(':');
                string ipAddr = parts[0];
                int portNum = (parts.Length > 1 && int.TryParse(parts[1], out int p)) ? p : 9000;

                server = new TcpListener(IPAddress.Parse(ipAddr), portNum);
                server.Start();
                running = true;

                StartButton.Visibility = Visibility.Collapsed;
                StopButton.Visibility = Visibility.Visible;

                _ = Task.Run(ServerLoop);

                MessageBox.Show($"Server {ipAddr}:{portNum} ilə görüntü qəbuluna başladı.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Xəta: " + ex.Message);
            }
        }

        private async Task ServerLoop()
        {
            while (running)
            {
                try
                {
                    var client = await server!.AcceptTcpClientAsync();
                    _ = Task.Run(() => ProcessClient(client));
                }
                catch { }
            }
        }

        private async Task ProcessClient(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            {
                byte[] sizeBytes = new byte[4];
                await stream.ReadAsync(sizeBytes, 0, 4);
                int dataSize = BitConverter.ToInt32(sizeBytes, 0);

                byte[] buffer = new byte[dataSize];
                int received = 0;
                while (received < dataSize)
                {
                    int read = await stream.ReadAsync(buffer, received, dataSize - received);
                    if (read == 0) break;
                    received += read;
                }

                await Dispatcher.InvokeAsync(() =>
                {
                    using var ms = new MemoryStream(buffer);
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = ms;
                    image.EndInit();
                    StreamDisplay.Source = image;
                });
            }
        }

        private void HandleStop(object sender, RoutedEventArgs e)
        {
            try
            {
                running = false;
                server?.Stop();
                StreamDisplay.Source = null;

                StopButton.Visibility = Visibility.Collapsed;
                StartButton.Visibility = Visibility.Visible;

                MessageBox.Show("Bağlantı dayandırıldı.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Xəta: " + ex.Message);
            }
        }
    }
}
