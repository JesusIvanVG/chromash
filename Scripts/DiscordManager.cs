using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Gestor de Discord Rich Presence mediante IPC nativo (discord-ipc-0..9) sin dependencias externas (Sprint 5).
/// Compatible con Linux, macOS (Unix Domain Sockets) y Windows (Named Pipes), con fallback silencioso si Discord no está en ejecución.
/// </summary>
public static class DiscordManager
{
	private const string DefaultClientId = "1294000000000000000"; // App ID de Chromash
	public static string CurrentState { get; private set; } = "En el Menú Principal";
	public static string CurrentDetails { get; private set; } = "Chromash — Neon Rhythm Runner";
	public static bool IsConnected { get; private set; } = false;

	private static readonly long _startTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
	private static bool _handshakeAttempted = false;
	private static Stream _ipcStream;
	private static Socket _unixSocket;
	private static readonly object _lock = new object();

	public static void UpdatePresence(string state, string details, string smallText = "")
	{
		CurrentState = state;
		CurrentDetails = details;

		_ = Task.Run(() =>
		{
			try
			{
				lock (_lock)
				{
					if (!IsConnected && !_handshakeAttempted)
					{
						TryConnectIpc();
					}

					if (!IsConnected || _ipcStream == null) return;

					var payload = new
					{
						cmd = "SET_ACTIVITY",
						args = new
						{
							pid = System.Environment.ProcessId,
							activity = new
							{
								state = state,
								details = details,
								timestamps = new { start = _startTimestamp },
								assets = new
								{
									large_image = "chromash_icon",
									large_text = $"Skin: {GameManager.ActiveSkin}",
									small_image = "neon_cube",
									small_text = string.IsNullOrEmpty(smallText) ? $"Muertes: {GameManager.TotalDeaths}" : smallText
								}
							}
						},
						nonce = Guid.NewGuid().ToString("N")
					};

					string json = JsonSerializer.Serialize(payload);
					SendIpcFrame(1, json);
				}
			}
			catch
			{
				IsConnected = false;
			}
		});
	}

	private static void TryConnectIpc()
	{
		_handshakeAttempted = true;
		try
		{
			if (OperatingSystem.IsWindows())
			{
				for (int i = 0; i < 10; i++)
				{
					try
					{
						var pipe = new NamedPipeClientStream(".", $"discord-ipc-{i}", PipeDirection.InOut, PipeOptions.Asynchronous);
						pipe.Connect(150);
						_ipcStream = pipe;
						break;
					}
					catch
					{
						// Intentar siguiente slot IPC
					}
				}
			}
			else
			{
				string runtimeDir = System.Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR")
					?? System.Environment.GetEnvironmentVariable("TMPDIR")
					?? "/tmp";

				for (int i = 0; i < 10; i++)
				{
					string socketPath = Path.Combine(runtimeDir, $"discord-ipc-{i}");
					if (!File.Exists(socketPath)) continue;

					var sock = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
					sock.ReceiveTimeout = 250;
					sock.SendTimeout = 250;
					sock.Connect(new UnixDomainSocketEndPoint(socketPath));
					_unixSocket = sock;
					_ipcStream = new NetworkStream(sock, ownsSocket: true);
					break;
				}
			}

			if (_ipcStream != null)
			{
				string handshake = JsonSerializer.Serialize(new { v = 1, client_id = DefaultClientId });
				SendIpcFrame(0, handshake);
				IsConnected = true;
			}
		}
		catch
		{
			IsConnected = false;
			_ipcStream = null;
		}
	}

	private static void SendIpcFrame(int opcode, string jsonPayload)
	{
		if (_ipcStream == null) return;
		byte[] payloadBytes = Encoding.UTF8.GetBytes(jsonPayload);
		byte[] header = new byte[8];
		BitConverter.GetBytes(opcode).CopyTo(header, 0);
		BitConverter.GetBytes(payloadBytes.Length).CopyTo(header, 4);

		_ipcStream.Write(header, 0, 8);
		_ipcStream.Write(payloadBytes, 0, payloadBytes.Length);
		_ipcStream.Flush();
	}
}
