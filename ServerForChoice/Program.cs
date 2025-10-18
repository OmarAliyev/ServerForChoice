using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Generic;
using System.Threading;

var port = 45678;
var localEP = new IPEndPoint(IPAddress.Any, port);
var server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
server.Bind(localEP);

Console.WriteLine($"UDP Server başladı: {localEP}");
Console.WriteLine("Client-lar gözlənilir...\n");

var clients = new List<EndPoint>();
var selectedPair = new List<EndPoint>();
var buffer = new byte[1024];

new Thread(() =>
{
    while (true)
    {
        Console.Write("\nCüt seç (məs: 1 2): ");
        var line = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(line)) continue;

        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            Console.WriteLine("Düzgün format: 1 2");
            continue;
        }

        if (int.TryParse(parts[0], out int n1) && int.TryParse(parts[1], out int n2))
        {
            lock (clients)
            {
                if (n1 > 0 && n1 <= clients.Count && n2 > 0 && n2 <= clients.Count)
                {
                    selectedPair.Clear();
                    selectedPair.Add(clients[n1 - 1]);
                    selectedPair.Add(clients[n2 - 1]);

                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"Cüt seçildi: {clients[n1 - 1]} ↔ {clients[n2 - 1]}");
                    Console.ResetColor();

                    string info = "Server: Siz artıq bir-birinizlə bağlısınız, yaza bilərsiniz.";
                    byte[] msg = Encoding.UTF8.GetBytes(info);
                    server.SendTo(msg, clients[n1 - 1]);
                    server.SendTo(msg, clients[n2 - 1]);
                }
                else
                {
                    Console.WriteLine("Yanlış nömrə!");
                }
            }
        }
    }
})
{ IsBackground = true }.Start();

while (true)
{
    EndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
    int len = server.ReceiveFrom(buffer, ref remoteEP);
    string msg = Encoding.UTF8.GetString(buffer, 0, len);

    lock (clients)
    {
        if (!clients.Exists(c => c.ToString() == remoteEP.ToString()))
        {
            clients.Add(remoteEP);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\nYeni client qoşuldu: {remoteEP}");
            Console.ResetColor();

            Console.WriteLine("\nHazırda qoşulan clientlər:");
            int i = 1;
            foreach (var c in clients)
                Console.WriteLine($"{i++}. {c}");
        }
    }

    if (selectedPair.Count == 2 && selectedPair.Exists(p => p.ToString() == remoteEP.ToString()))
    {
        EndPoint target = selectedPair[0].ToString() == remoteEP.ToString() ? selectedPair[1] : selectedPair[0];
        string text = $"[Qarşı tərəf] > {msg}";
        byte[] data = Encoding.UTF8.GetBytes(text);
        server.SendTo(data, target);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"{remoteEP} → {target}: {msg}");
        Console.ResetColor();
    }
}
