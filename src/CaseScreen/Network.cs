using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace Stagehand
{
    sealed class NetworkReading
    {
        public double? DownMbps, UpMbps, PingMs;
    }

    sealed class NetworkMonitor
    {
        const string PingTarget = "1.1.1.1";
        static readonly TimeSpan PingEvery = TimeSpan.FromSeconds(5);
        long received, sent;
        DateTime countedAt = DateTime.MinValue, pingedAt = DateTime.MinValue;
        double? pingMs;
        bool pinging;

        public NetworkReading Read()
        {
            var reading = new NetworkReading { PingMs = pingMs };
            var adapters = NetworkInterface.GetAllNetworkInterfaces().Where(adapter =>
                adapter.OperationalStatus == OperationalStatus.Up
                && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback
                && adapter.NetworkInterfaceType != NetworkInterfaceType.Tunnel
                && adapter.GetIPProperties().GatewayAddresses.Any(gateway => !gateway.Address.Equals(System.Net.IPAddress.Any))).ToList();
            var nowReceived = adapters.Sum(adapter => adapter.GetIPStatistics().BytesReceived);
            var nowSent = adapters.Sum(adapter => adapter.GetIPStatistics().BytesSent);
            var now = DateTime.UtcNow;
            var seconds = (now - countedAt).TotalSeconds;
            if (seconds > 0 && seconds < 10 && nowReceived >= received && nowSent >= sent)
            {
                reading.DownMbps = (nowReceived - received) * 8 / seconds / 1e6;
                reading.UpMbps = (nowSent - sent) * 8 / seconds / 1e6;
            }
            received = nowReceived;
            sent = nowSent;
            countedAt = now;
            if (!pinging && now - pingedAt >= PingEvery)
            {
                pingedAt = now;
                _ = PingAsync();
            }
            return reading;
        }

        async Task PingAsync()
        {
            pinging = true;
            try
            {
                using (var ping = new Ping())
                {
                    var reply = await ping.SendPingAsync(PingTarget, 1000);
                    pingMs = reply.Status == IPStatus.Success ? reply.RoundtripTime : (double?)null;
                }
            }
            catch (PingException)
            {
                pingMs = null;
            }
            finally
            {
                pinging = false;
            }
        }
    }
}
