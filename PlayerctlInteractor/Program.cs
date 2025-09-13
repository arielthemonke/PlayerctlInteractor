using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;

namespace PlayerctlInteractor;

public class Program
{
    private static string _playerctlDir = "/usr/bin/playerctl"; // you can change this if you have playerctl in another dir
    private static string _url = "http://127.0.0.1:6767/"; // can change this too but it has to match the one in the mod, so change both if you do
    
    private static async Task Main(string[] args)
    {
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add(_url);
        listener.Start();
        Console.WriteLine(
            " ____  _        _ __   _______ ____   ____ _____ _     \n|  _ \\| |      / \\\\ \\ / / ____|  _ \\ / ___|_   _| |    \n| |_) | |     / _ \\\\ V /|  _| | |_) | |     | | | |    \n|  __/| |___ / ___ \\| | | |___|  _ <| |___  | | | |___ \n|_|   |_____/_/   \\_\\_| |_____|_| \\_\\\\____| |_| |_____|\n                                                       \n ___ _   _ _____ _____ ____      _    ____ _____ ___  ____  \n|_ _| \\ | |_   _| ____|  _ \\    / \\  / ___|_   _/ _ \\|  _ \\ \n | ||  \\| | | | |  _| | |_) |  / _ \\| |     | || | | | |_) |\n | || |\\  | | | | |___|  _ <  / ___ \\ |___  | || |_| |  _ < \n|___|_| \\_| |_| |_____|_| \\_\\/_/   \\_\\____| |_| \\___/|_| \\_\\");

        while (true)
        {
            var context = listener.GetContext();
            await HandleRequest(context);
        }
    }

    private static async Task HandleRequest(HttpListenerContext context)
    {
        string response;
        string path = context.Request.Url.AbsolutePath;
        if (path == "/status")
        {
            response = RunPlayerctl("status");
        }
        else if (path == "/cover")
        {
            response = RunPlayerctl("metadata", "mpris:artUrl");
        }
        else if (path == "/metadata")
        {
            response = RunPlayerctl("metadata", "--format", "'{{title}} - {{artist}}'");
        }
        else if (path == "/artist")
        {
            response = RunPlayerctl("metadata", "artist");
        }
        else if (path == "/title")
        {
            response = RunPlayerctl("metadata", "title");
        }
        else if (path == "/duration")
        {
            string lengthStr = RunPlayerctl("metadata", "mpris:length");
            if (long.TryParse(lengthStr, out long microseconds))
            {
                long seconds = microseconds / 1_000_000;
                response = seconds.ToString();
            }
            else
            {
                response = "0";
            }
        }
        else if (path == "/position")
        {
            string pos = RunPlayerctl("position");
            if (double.TryParse(pos, out double posSeconds))
            {
                response = posSeconds.ToString();
            }
            else
            {
                response = "0";
            }
        }
        else if (path.StartsWith("/cmd"))
        {
            var op = context.Request.QueryString["op"];
            if (!string.IsNullOrEmpty(op) && 
                (op == "play-pause" || op == "next" || op == "previous"))
            {
                response = RunPlayerctl(op);
            }
            else
            {
                context.Response.StatusCode = 400;
                response = JsonSerializer.Serialize(new { ok = false, error = "bad op" });
            }
        }
        else
        {
            context.Response.StatusCode = 404;
            response = JsonSerializer.Serialize(new { ok = false, error = "not found :/" });
        }

        byte[] buffer = Encoding.UTF8.GetBytes(response);
        context.Response.ContentType = "application/json";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        context.Response.Close();
    }
    
    private static string RunPlayerctl(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _playerctlDir,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var arg in args) psi.ArgumentList.Add(arg);

            using var process = Process.Start(psi);
            process?.WaitForExit(2000);
            return process.StandardOutput.ReadToEnd().Trim();
        }
        catch
        {
            return "";
        }
    }
}